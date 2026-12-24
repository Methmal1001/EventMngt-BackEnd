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

namespace EventMngt.Application.Features.Billing;

public sealed record InvoiceDto(Guid Id, string Number, Guid VendorId, string VendorName, InvoiceKind Kind, string Description, BillingCycle BillingCycle,
    DateOnly PeriodStart, DateOnly PeriodEnd, decimal Amount, InvoiceStatus Status, DateOnly DueDate, bool IsOverdue, DateTime? PaidAtUtc, string? PaymentNote, string? VoidReason);
public sealed record CreateInvoiceRequest(Guid VendorId, InvoiceKind Kind, string Description, BillingCycle BillingCycle, DateOnly PeriodStart, DateOnly PeriodEnd, decimal Amount, DateOnly DueDate, Guid? ReferenceId);
public sealed record MarkPaidRequest(string PaymentNote);
public sealed record VoidInvoiceRequest(string Reason);

public sealed class InvoiceQuery : PageQuery
{
    public InvoiceStatus? Status { get; set; }
    public Guid? VendorId { get; set; }
}

public sealed class CreateInvoiceRequestValidator : AbstractValidator<CreateInvoiceRequest>
{
    public CreateInvoiceRequestValidator()
    {
        RuleFor(x => x.VendorId).NotEmpty();
        RuleFor(x => x.Kind).IsInEnum();
        RuleFor(x => x.BillingCycle).IsInEnum();
        RuleFor(x => x.Description).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Amount).GreaterThan(0).LessThan(100_000_000);
        RuleFor(x => x.PeriodEnd).GreaterThanOrEqualTo(x => x.PeriodStart);
        RuleFor(x => x.DueDate).GreaterThanOrEqualTo(x => x.PeriodStart);
    }
}

public sealed class MarkPaidRequestValidator : AbstractValidator<MarkPaidRequest>
{
    public MarkPaidRequestValidator() => RuleFor(x => x.PaymentNote).NotEmpty().WithMessage("Record how it was paid (e.g. bank transfer reference).").MaximumLength(300);
}

public sealed class VoidInvoiceRequestValidator : AbstractValidator<VoidInvoiceRequest>
{
    public VoidInvoiceRequestValidator() => RuleFor(x => x.Reason).NotEmpty().MaximumLength(300);
}

public interface IInvoiceService
{
    Task<PagedResult<InvoiceDto>> ListAsync(InvoiceQuery query, CancellationToken ct);
    Task<PagedResult<InvoiceDto>> MineAsync(InvoiceQuery query, CancellationToken ct);
    Task<InvoiceDto> GetAsync(Guid id, CancellationToken ct);
    Task<InvoiceDto> CreateAsync(CreateInvoiceRequest request, CancellationToken ct);
    Task<InvoiceDto> MarkPaidAsync(Guid id, MarkPaidRequest request, CancellationToken ct);
    Task<InvoiceDto> VoidAsync(Guid id, VoidInvoiceRequest request, CancellationToken ct);
}

/// <summary>Invoices only record what is owed and when an admin confirms payment. No card or online payment is processed.</summary>
public sealed class InvoiceService(IAppDbContext db, ICurrentUser currentUser, TimeProvider clock, INotificationService notifications)
    : ServiceBase(db, currentUser, clock), IInvoiceService
{
    private IQueryable<InvoiceDto> Project(IQueryable<Invoice> q)
    {
        var today = Today;
        return q.Select(i => new InvoiceDto(i.Id, i.Number, i.VendorId, i.Vendor.Name, i.Kind, i.Description, i.BillingCycle, i.PeriodStart, i.PeriodEnd, i.Amount,
            i.Status, i.DueDate, i.Status == InvoiceStatus.Unpaid && i.DueDate < today, i.PaidAtUtc, i.PaymentNote, i.VoidReason));
    }

    private static IQueryable<Invoice> Filter(IQueryable<Invoice> q, InvoiceQuery f)
    {
        if (f.Status is { } s) q = q.Where(i => i.Status == s);
        if (f.VendorId is { } v) q = q.Where(i => i.VendorId == v);
        if (!string.IsNullOrWhiteSpace(f.Search)) q = q.Where(i => i.Number.Contains(f.Search) || i.Vendor.Name.Contains(f.Search));
        return q.OrderByDescending(i => i.CreatedAtUtc);
    }

    public Task<PagedResult<InvoiceDto>> ListAsync(InvoiceQuery q, CancellationToken ct) =>
        Project(Filter(Db.Invoices.AsNoTracking().WithInactive(q.IncludeInactive), q)).ToPagedAsync(q, ct);

    public async Task<PagedResult<InvoiceDto>> MineAsync(InvoiceQuery q, CancellationToken ct)
    {
        var vendorId = await MyVendorIdAsync(ct) ?? throw new NotFoundException("Vendor profile", "me");
        q.VendorId = vendorId;
        return await Project(Filter(Db.Invoices.AsNoTracking(), q)).ToPagedAsync(q, ct);
    }

    public async Task<InvoiceDto> GetAsync(Guid id, CancellationToken ct)
    {
        var vendorId = await MyVendorIdAsync(ct);
        return await Project(Db.Invoices.AsNoTracking().Where(i => i.Id == id && (CurrentUser.IsAdmin || i.VendorId == vendorId))).FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("Invoice", id);
    }

    public async Task<InvoiceDto> CreateAsync(CreateInvoiceRequest r, CancellationToken ct)
    {
        var vendor = await Db.Vendors.GetOrThrowAsync(r.VendorId, ct);
        var count = await Db.Invoices.IgnoreQueryFilters().CountAsync(i => i.CreatedAtUtc.Year == UtcNow.Year, ct);
        var invoice = new Invoice
        {
            Number = $"INV-{UtcNow:yyyy}-{count + 1:D5}", VendorId = vendor.Id, Kind = r.Kind, Description = r.Description.Trim(), BillingCycle = r.BillingCycle,
            PeriodStart = r.PeriodStart, PeriodEnd = r.PeriodEnd, Amount = r.Amount, DueDate = r.DueDate, ReferenceId = r.ReferenceId,
        };
        Db.Invoices.Add(invoice);
        notifications.Notify(vendor.OwnerUserId, NotificationType.System, $"New invoice {invoice.Number}", $"LKR {r.Amount:N0} due {r.DueDate:d MMM yyyy}", "/vendor/billing");
        await Db.SaveChangesAsync(ct);
        return await GetAsync(invoice.Id, ct);
    }

    public async Task<InvoiceDto> MarkPaidAsync(Guid id, MarkPaidRequest r, CancellationToken ct)
    {
        var i = await Db.Invoices.GetOrThrowAsync(id, ct);
        if (i.Status != InvoiceStatus.Unpaid) throw new BusinessRuleException($"This invoice is already {i.Status.ToString().ToLowerInvariant()}.");
        i.Status = InvoiceStatus.Paid;
        i.PaidAtUtc = UtcNow;
        i.PaymentNote = r.PaymentNote.Trim();
        await Db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task<InvoiceDto> VoidAsync(Guid id, VoidInvoiceRequest r, CancellationToken ct)
    {
        var i = await Db.Invoices.GetOrThrowAsync(id, ct);
        if (i.Status == InvoiceStatus.Void) throw new BusinessRuleException("This invoice is already void.");
        i.Status = InvoiceStatus.Void;
        i.VoidReason = r.Reason.Trim();
        await Db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }
}
