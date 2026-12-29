using EventMngt.Application.Common.Exceptions;
using EventMngt.Application.Common.Extensions;
using EventMngt.Application.Common.Interfaces;
using EventMngt.Application.Common.Models;
using EventMngt.Application.Features.Common;
using EventMngt.Application.Features.Notifications;
using EventMngt.Domain.Common;
using EventMngt.Domain.Entities.Billing;
using EventMngt.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EventMngt.Application.Features.Billing;

public sealed record PlanPriceDto(MembershipPlan Plan, decimal Monthly, decimal Yearly);
public sealed record PaymentInstructionsDto(bool Configured, string BankName, string AccountName, string AccountNumber, string Branch, string? SwiftCode,
    string Instructions, int ReviewWorkingDays, IReadOnlyList<PlanPriceDto> Prices);

public sealed record PaymentSubmissionDto(Guid Id, string Reference, Guid VendorId, string VendorName, string VendorSlug, Guid InvoiceId, string InvoiceNumber,
    PaymentPurpose Purpose, MembershipPlan? Plan, BillingCycle BillingCycle, decimal Amount, PaymentMethod Method, DateOnly PaidOn, string? BankReference,
    string PayerName, string? PayerNote, string ProofFileName, string ProofContentType, long ProofSizeBytes, PaymentReviewStatus Status,
    DateTime SubmittedAtUtc, DateTime ReviewDueUtc, bool IsOverdue, DateTime? ReviewedAtUtc, string? ReviewerName, string? ReviewNote,
    string? ProofUrl, string ProofOriginalContentType, string ProofStoredFileName);

public sealed record PaymentVendorDto(string Name, string Slug, string OwnerName, string OwnerEmail, string? OwnerPhone, string? BusinessEmail, string? BusinessPhone,
    string ServiceType, string District, string? Address, string? RegistrationNo, AccountStatus Status, MembershipPlan Membership, DateTime CreatedAtUtc);
public sealed record PaymentInvoiceDto(string Number, string Description, DateOnly PeriodStart, DateOnly PeriodEnd, DateOnly DueDate, InvoiceStatus Status,
    DateTime? PaidAtUtc, string? PaymentNote, DateTime CreatedAtUtc);
/// <summary>Everything the printed approval record shows.</summary>
public sealed record PaymentRecordDto(PaymentSubmissionDto Submission, PaymentVendorDto Vendor, PaymentInvoiceDto Invoice, string ProofSha256);

/// <summary>Form fields sent with the proof file (multipart). InvoiceId may be left out: the vendor's open membership invoice is used.</summary>
public sealed record SubmitPaymentRequest(Guid? InvoiceId, PaymentMethod Method, DateOnly PaidOn, string? BankReference, string PayerName, string? PayerNote);
public sealed record ApprovePaymentRequest(string? Note);
public sealed record RejectPaymentRequest(string Reason);
public sealed record ProofFile(string FullPath, string FileName, string ContentType);

public sealed class PaymentQuery : PageQuery
{
    public PaymentReviewStatus? Status { get; set; }
    public Guid? VendorId { get; set; }
}

public sealed class SubmitPaymentRequestValidator : AbstractValidator<SubmitPaymentRequest>
{
    public SubmitPaymentRequestValidator(TimeProvider clock)
    {
        RuleFor(x => x.Method).IsInEnum();
        RuleFor(x => x.PaidOn)
            .Must(d => d <= DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime).AddDays(1)).WithMessage("The payment date can't be in the future.")
            .Must(d => d >= DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime).AddDays(-180)).WithMessage("The payment date is too far in the past.");
        RuleFor(x => x.PayerName).NotEmpty().WithMessage("Enter the name the payment was made in.").MaximumLength(150);
        RuleFor(x => x.BankReference).MaximumLength(100);
        RuleFor(x => x.PayerNote).MaximumLength(500);
    }
}

public sealed class RejectPaymentRequestValidator : AbstractValidator<RejectPaymentRequest>
{
    public RejectPaymentRequestValidator() => RuleFor(x => x.Reason).NotEmpty().WithMessage("Tell the vendor why, so they can send a correct proof.").MaximumLength(500);
}

public sealed class ApprovePaymentRequestValidator : AbstractValidator<ApprovePaymentRequest>
{
    public ApprovePaymentRequestValidator() => RuleFor(x => x.Note).MaximumLength(500);
}

/// <summary>Review deadline: the end of the Nth working day (Monday to Friday) after the proof arrives, in the business time zone.</summary>
public static class WorkingDays
{
    public static DateTime DueUtc(DateTime submittedUtc, int workingDays, TimeZoneInfo zone)
    {
        var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(submittedUtc, DateTimeKind.Utc), zone).Date;
        var added = 0;
        while (added < Math.Max(1, workingDays))
        {
            local = local.AddDays(1);
            if (local.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday)) added++;
        }
        var endOfDay = DateTime.SpecifyKind(local.AddDays(1).AddTicks(-1), DateTimeKind.Unspecified);
        return TimeZoneInfo.ConvertTimeToUtc(endOfDay, zone);
    }

    public static TimeZoneInfo Zone(string id)
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
        catch (TimeZoneNotFoundException) { return TimeZoneInfo.CreateCustomTimeZone("UTC+05:30", TimeSpan.FromMinutes(330), "Sri Lanka", "Sri Lanka"); }
    }
}

public interface IPaymentService
{
    PaymentInstructionsDto Instructions();
    /// <summary>Records the payment and saves the slip as "{reference}_{invoice}.pdf". publicApiUrl is used for the stored proof URL.</summary>
    Task<PaymentSubmissionDto> SubmitAsync(SubmitPaymentRequest request, ProofUpload upload, string publicApiUrl, CancellationToken ct);
    Task<IReadOnlyList<PaymentSubmissionDto>> MineAsync(CancellationToken ct);
    Task<PagedResult<PaymentSubmissionDto>> ListAsync(PaymentQuery query, CancellationToken ct);
    Task<PaymentRecordDto> GetAsync(Guid id, CancellationToken ct);
    Task<ProofFile> ProofAsync(Guid id, CancellationToken ct);
    Task<PaymentRecordDto> ApproveAsync(Guid id, ApprovePaymentRequest request, CancellationToken ct);
    Task<PaymentRecordDto> RejectAsync(Guid id, RejectPaymentRequest request, CancellationToken ct);
}

/// <summary>Offline payment proofs: vendors send them, admins approve or reject them by hand. Approval marks the invoice paid and starts the plan.</summary>
public sealed class PaymentService(IAppDbContext db, ICurrentUser currentUser, TimeProvider clock, INotificationService notifications, IEmailSender email,
    IOptions<PaymentOptions> options, IOptions<AppUrlOptions> urls, IPaymentProofStorage storage, ILogger<PaymentService> logger)
    : ServiceBase(db, currentUser, clock), IPaymentService
{
    private readonly PaymentOptions _options = options.Value;

    public PaymentInstructionsDto Instructions() => new(_options.IsBankConfigured, _options.BankName, _options.AccountName, _options.AccountNumber, _options.Branch,
        _options.SwiftCode, _options.Instructions, _options.ReviewWorkingDays,
        [new(MembershipPlan.Pro, MembershipPricing.Price(MembershipPlan.Pro, BillingCycle.Monthly), MembershipPricing.Price(MembershipPlan.Pro, BillingCycle.Yearly)),
         new(MembershipPlan.Premium, MembershipPricing.Price(MembershipPlan.Premium, BillingCycle.Monthly), MembershipPricing.Price(MembershipPlan.Premium, BillingCycle.Yearly))]);

    private IQueryable<PaymentSubmissionDto> Project(IQueryable<PaymentSubmission> q)
    {
        var now = UtcNow;
        return q.Select(p => new PaymentSubmissionDto(p.Id, p.Reference, p.VendorId, p.Vendor.Name, p.Vendor.Slug, p.InvoiceId, p.Invoice.Number, p.Purpose, p.Plan,
            p.BillingCycle, p.Amount, p.Method, p.PaidOn, p.BankReference, p.PayerName, p.PayerNote, p.ProofFileName, p.ProofContentType, p.ProofSizeBytes, p.Status,
            p.SubmittedAtUtc, p.ReviewDueUtc, p.Status == PaymentReviewStatus.Pending && p.ReviewDueUtc < now, p.ReviewedAtUtc, p.ReviewerName, p.ReviewNote,
            p.ProofUrl, p.ProofOriginalContentType == "" ? p.ProofContentType : p.ProofOriginalContentType, p.ProofStoragePath));
    }

    public async Task<PaymentSubmissionDto> SubmitAsync(SubmitPaymentRequest r, ProofUpload upload, string publicApiUrl, CancellationToken ct)
    {
        var vendorId = await MyVendorIdAsync(ct) ?? throw new BusinessRuleException("Create your business profile first.");
        var vendor = await Db.Vendors.FirstAsync(v => v.Id == vendorId, ct);
        if (vendor.Status is AccountStatus.Suspended or AccountStatus.Closed) throw new ForbiddenException("This business profile is not active.");

        var invoice = r.InvoiceId is { } invoiceId
            ? await Db.Invoices.FirstOrDefaultAsync(i => i.Id == invoiceId && i.VendorId == vendorId, ct) ?? throw new NotFoundException("Invoice", invoiceId)
            : await Db.Invoices.Where(i => i.VendorId == vendorId && i.Kind == InvoiceKind.Membership && i.Status == InvoiceStatus.Unpaid)
                .OrderByDescending(i => i.CreatedAtUtc).FirstOrDefaultAsync(ct) ?? throw new BusinessRuleException("There is no unpaid plan invoice to pay. Choose a plan first.");
        if (invoice.Status != InvoiceStatus.Unpaid) throw new BusinessRuleException($"Invoice {invoice.Number} is already {invoice.Status.ToString().ToLowerInvariant()}.");
        if (await Db.PaymentSubmissions.AnyAsync(p => p.InvoiceId == invoice.Id && p.Status == PaymentReviewStatus.Pending, ct))
            throw new ConflictException("A payment proof for this invoice is already waiting for review.");

        var count = await Db.PaymentSubmissions.IgnoreQueryFilters().CountAsync(p => p.SubmittedAtUtc.Year == UtcNow.Year, ct);
        var submission = new PaymentSubmission
        {
            Reference = $"PAY-{UtcNow:yyyy}-{count + 1:D5}", VendorId = vendorId, InvoiceId = invoice.Id,
            Purpose = invoice.Plan is null ? PaymentPurpose.Invoice : vendor.Status == AccountStatus.PendingPayment ? PaymentPurpose.Registration : PaymentPurpose.PlanChange,
            Plan = invoice.Plan, BillingCycle = invoice.BillingCycle, Amount = invoice.Amount,
            Method = r.Method, PaidOn = r.PaidOn, BankReference = Clean(r.BankReference), PayerName = r.PayerName.Trim(), PayerNote = Clean(r.PayerNote),
            ProofFileName = upload.FileName, ProofOriginalContentType = upload.ContentType,
            SubmittedAtUtc = UtcNow, ReviewDueUtc = WorkingDays.DueUtc(UtcNow, _options.ReviewWorkingDays, WorkingDays.Zone(_options.TimeZone)),
        };
        // Saved as e.g. PAY-2026-00001_INV-2026-00005.pdf, so the file on disk can be matched to the record and the invoice
        var proof = await storage.SaveAsPdfAsync(upload, $"{submission.Reference}_{invoice.Number}", ct);
        submission.ProofStoragePath = proof.StoragePath;
        submission.ProofContentType = proof.ContentType;
        submission.ProofSizeBytes = proof.SizeBytes;
        submission.ProofSha256 = proof.Sha256;
        var apiUrl = string.IsNullOrWhiteSpace(_options.PublicApiUrl) ? publicApiUrl : _options.PublicApiUrl;
        submission.ProofUrl = $"{apiUrl.TrimEnd('/')}/api/v1/payments/{submission.Id}/proof";
        Db.PaymentSubmissions.Add(submission);

        var admins = await Db.UserRoles.Where(ur => ur.Role.Name == RoleNames.Admin).Select(ur => ur.UserId).Distinct().ToListAsync(ct);
        foreach (var admin in admins)
            notifications.Notify(admin, NotificationType.System, $"Payment proof {submission.Reference} to review", $"{vendor.Name} · LKR {submission.Amount:N0} · {submission.Purpose}", "/admin/payment-proofs");
        try
        {
            await Db.SaveChangesAsync(ct);
        }
        catch
        {
            storage.Delete(proof.StoragePath); // nothing was recorded, so don't keep the file
            throw;
        }
        return await Project(Db.PaymentSubmissions.AsNoTracking().Where(p => p.Id == submission.Id)).FirstAsync(ct);
    }

    public async Task<IReadOnlyList<PaymentSubmissionDto>> MineAsync(CancellationToken ct)
    {
        var vendorId = await MyVendorIdAsync(ct) ?? throw new NotFoundException("Vendor profile", "me");
        return await Project(Db.PaymentSubmissions.AsNoTracking().Where(p => p.VendorId == vendorId).OrderByDescending(p => p.SubmittedAtUtc)).ToListAsync(ct);
    }

    public Task<PagedResult<PaymentSubmissionDto>> ListAsync(PaymentQuery q, CancellationToken ct)
    {
        var query = Db.PaymentSubmissions.AsNoTracking().WithInactive(q.IncludeInactive);
        if (q.Status is { } s) query = query.Where(p => p.Status == s);
        if (q.VendorId is { } v) query = query.Where(p => p.VendorId == v);
        if (!string.IsNullOrWhiteSpace(q.Search))
            query = query.Where(p => p.Reference.Contains(q.Search) || p.Vendor.Name.Contains(q.Search) || p.Invoice.Number.Contains(q.Search) || (p.BankReference ?? "").Contains(q.Search));
        // Pending first, oldest deadline first; then the most recent decisions
        query = query.OrderBy(p => p.Status == PaymentReviewStatus.Pending ? 0 : 1).ThenBy(p => p.Status == PaymentReviewStatus.Pending ? p.ReviewDueUtc : DateTime.MaxValue)
            .ThenByDescending(p => p.ReviewedAtUtc);
        return Project(query).ToPagedAsync(q, ct);
    }

    private async Task<PaymentSubmission> VisibleAsync(Guid id, CancellationToken ct)
    {
        var p = await Db.PaymentSubmissions.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Payment proof", id);
        if (!CurrentUser.IsAdmin && p.VendorId != await MyVendorIdAsync(ct)) throw new NotFoundException("Payment proof", id);
        return p;
    }

    public async Task<PaymentRecordDto> GetAsync(Guid id, CancellationToken ct)
    {
        await VisibleAsync(id, ct);
        var submission = await Project(Db.PaymentSubmissions.AsNoTracking().Where(p => p.Id == id)).FirstAsync(ct);
        var extra = await Db.PaymentSubmissions.AsNoTracking().Where(p => p.Id == id).Select(p => new
        {
            Vendor = new PaymentVendorDto(p.Vendor.Name, p.Vendor.Slug, p.Vendor.Owner.Name, p.Vendor.Owner.Email, p.Vendor.Owner.PhoneNumber, p.Vendor.Email, p.Vendor.Phone,
                p.Vendor.ServiceType.Name, p.Vendor.District, p.Vendor.Address, p.Vendor.RegistrationNo, p.Vendor.Status, p.Vendor.Membership, p.Vendor.CreatedAtUtc),
            Invoice = new PaymentInvoiceDto(p.Invoice.Number, p.Invoice.Description, p.Invoice.PeriodStart, p.Invoice.PeriodEnd, p.Invoice.DueDate, p.Invoice.Status,
                p.Invoice.PaidAtUtc, p.Invoice.PaymentNote, p.Invoice.CreatedAtUtc),
            p.ProofSha256,
        }).FirstAsync(ct);
        return new PaymentRecordDto(submission, extra.Vendor, extra.Invoice, extra.ProofSha256);
    }

    public async Task<ProofFile> ProofAsync(Guid id, CancellationToken ct)
    {
        var p = await VisibleAsync(id, ct);
        var path = storage.FullPath(p.ProofStoragePath) ?? throw new NotFoundException("Proof file", id);
        // PDFs are offered under their stored name (PAY-…_INV-….pdf); older image slips keep the name they were sent with
        return new ProofFile(path, p.ProofContentType == PaymentProofFiles.Pdf ? Path.GetFileName(p.ProofStoragePath) : p.ProofFileName, p.ProofContentType);
    }

    public async Task<PaymentRecordDto> ApproveAsync(Guid id, ApprovePaymentRequest r, CancellationToken ct)
    {
        var p = await Db.PaymentSubmissions.Include(x => x.Invoice).Include(x => x.Vendor).ThenInclude(v => v.Owner).FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new NotFoundException("Payment proof", id);
        if (p.Status != PaymentReviewStatus.Pending) throw new BusinessRuleException($"This payment proof was already {p.Status.ToString().ToLowerInvariant()}.");
        if (p.Invoice.Status != InvoiceStatus.Unpaid) throw new BusinessRuleException($"Invoice {p.Invoice.Number} is {p.Invoice.Status.ToString().ToLowerInvariant()}, so this proof can't be approved.");

        var reviewer = await ReviewerAsync(ct);
        p.Status = PaymentReviewStatus.Approved;
        p.ReviewedAtUtc = UtcNow;
        p.ReviewedByUserId = CurrentUser.UserId;
        p.ReviewerName = reviewer;
        p.ReviewNote = Clean(r.Note);

        p.Invoice.Status = InvoiceStatus.Paid;
        p.Invoice.PaidAtUtc = UtcNow;
        p.Invoice.PaymentNote = Trim($"{MethodLabel(p.Method)} {p.BankReference} · proof {p.Reference} approved by {reviewer}".Replace("  ", " "), 300);

        var vendor = p.Vendor;
        var activated = vendor.Status == AccountStatus.PendingPayment;
        if (p.Invoice.Plan is { } plan) vendor.Membership = plan;
        if (activated)
        {
            vendor.Status = AccountStatus.Active;
            // Listings prepared while waiting go to the normal listing review now
            var drafts = await Db.Listings.Include(l => l.Packages).Where(l => l.VendorId == vendor.Id && l.Status == ListingStatus.Draft && l.Packages.Any()).ToListAsync(ct);
            foreach (var l in drafts)
            {
                l.Submit(UtcNow);
                Db.ListingModerationLogs.Add(new Domain.Entities.Listings.ListingModerationLog
                {
                    ListingId = l.Id, Action = ModerationAction.Submitted, Note = "Sent for review after the plan payment was approved", ActorUserId = CurrentUser.UserId, ActorName = "VELORA team",
                });
            }
        }

        var title = activated ? "Payment approved: your business profile is active" : $"Payment approved: {p.Invoice.Number} is paid";
        var body = p.Invoice.Plan is { } newPlan ? $"You're now on the {newPlan} plan." : $"LKR {p.Amount:N0} received.";
        notifications.Notify(vendor.OwnerUserId, NotificationType.System, title, body, activated ? "/vendor/dashboard" : "/vendor/settings#membership");
        await Db.SaveChangesAsync(ct);
        await SendAsync(vendor.Owner.Email, title, $"Hello {vendor.Owner.Name},\n\n{body}\nPayment reference: {p.Reference}\nInvoice: {p.Invoice.Number}\n\n{urls.Value.Link("/vendor/dashboard")}", ct);
        return await GetAsync(id, ct);
    }

    public async Task<PaymentRecordDto> RejectAsync(Guid id, RejectPaymentRequest r, CancellationToken ct)
    {
        var p = await Db.PaymentSubmissions.Include(x => x.Invoice).Include(x => x.Vendor).ThenInclude(v => v.Owner).FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new NotFoundException("Payment proof", id);
        if (p.Status != PaymentReviewStatus.Pending) throw new BusinessRuleException($"This payment proof was already {p.Status.ToString().ToLowerInvariant()}.");
        p.Status = PaymentReviewStatus.Rejected;
        p.ReviewedAtUtc = UtcNow;
        p.ReviewedByUserId = CurrentUser.UserId;
        p.ReviewerName = await ReviewerAsync(ct);
        p.ReviewNote = r.Reason.Trim();

        const string title = "Payment proof not accepted";
        var body = $"{p.Reference}: {p.ReviewNote} Please send a new proof.";
        notifications.Notify(p.Vendor.OwnerUserId, NotificationType.System, title, body, "/vendor/payment");
        await Db.SaveChangesAsync(ct);
        await SendAsync(p.Vendor.Owner.Email, title, $"Hello {p.Vendor.Owner.Name},\n\n{body}\n\n{urls.Value.Link("/vendor/payment")}", ct);
        return await GetAsync(id, ct);
    }

    private async Task<string> ReviewerAsync(CancellationToken ct)
    {
        var me = CurrentUser.RequireUserId();
        return await Db.Users.Where(u => u.Id == me).Select(u => u.Name).FirstOrDefaultAsync(ct) ?? "Admin";
    }

    /// <summary>The decision is saved either way; a failed email is only logged.</summary>
    private async Task SendAsync(string to, string subject, string body, CancellationToken ct)
    {
        try { await email.SendAsync(to, subject, body, ct); }
        catch (Exception ex) { logger.LogWarning(ex, "Could not email {Subject}", subject); }
    }

    private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
    private static string MethodLabel(PaymentMethod m) => m switch
    {
        PaymentMethod.BankTransfer => "Bank transfer",
        PaymentMethod.CashDeposit => "Cash deposit",
        PaymentMethod.OnlineBanking => "Online banking",
        PaymentMethod.Cheque => "Cheque deposit",
        _ => "Other",
    };

    private static string Trim(string s, int max) => s.Length <= max ? s : s[..max];
}
