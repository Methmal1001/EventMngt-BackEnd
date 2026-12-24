using EventMngt.Application.Common.Extensions;
using EventMngt.Application.Common.Interfaces;
using EventMngt.Application.Common.Models;
using EventMngt.Application.Features.Common;
using EventMngt.Domain.Common;
using EventMngt.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using EventMngt.Domain.Entities.Bookings;
using EventMngt.Domain.Entities.Catalog;
using EventMngt.Domain.Entities.Gamification;
using EventMngt.Domain.Entities.Listings;
using EventMngt.Domain.Entities.Messaging;
using EventMngt.Domain.Entities.Planning;
using EventMngt.Domain.Entities.Promotions;
using EventMngt.Domain.Entities.Reviews;
using EventMngt.Domain.Entities.Site;
using EventMngt.Domain.Entities.Vendors;
using EventMngt.Domain.Entities.Engagement;
using EventMngt.Domain.Entities.Billing;

namespace EventMngt.Application.Features.Admin;

public sealed record DashboardStatsDto(int Customers, int Vendors, int VerifiedVendors, int PendingVerifications, int PublishedListings, int ListingsToReview,
    int OpenQuoteRequests, int ConfirmedBookings, int CompletedBookings, int Reviews, int FlaggedReviews, int NewEnquiries, decimal UnpaidInvoicesTotal,
    int ErrorsLast24h, int FailedLoginsLast24h);

public sealed record AuditLogDto(long Id, Guid? UserId, string? UserEmail, AuditAction Action, string EntityName, string EntityId, string? OldValues, string? NewValues,
    string? ChangedColumns, string? IpAddress, string? CorrelationId, DateTime CreatedAtUtc);
public sealed record RequestLogDto(long Id, string CorrelationId, string Method, string Path, string? QueryString, int StatusCode, long DurationMs, Guid? UserId, string? IpAddress, DateTime CreatedAtUtc);
public sealed record ErrorLogDto(long Id, string CorrelationId, string Message, string? ExceptionType, string? StackTrace, string? Path, string? Method, Guid? UserId, string? IpAddress, DateTime CreatedAtUtc);
public sealed record LoginHistoryDto(long Id, Guid? UserId, string Email, bool IsSuccess, string? FailureReason, string? IpAddress, string? UserAgent, DateTime CreatedAtUtc);
public sealed record SystemLogDto(long Id, string? Level, string? Message, string? Exception, DateTime TimeStamp);

public sealed class LogQuery : PageQuery
{
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public Guid? UserId { get; set; }
    public string? EntityName { get; set; }
    public string? EntityId { get; set; }
    public string? CorrelationId { get; set; }
    public int? StatusCode { get; set; }
    public bool? IsSuccess { get; set; }
    public string? Level { get; set; }
}

/// <summary>"Delete" for logs: archive (IsActiveStatus = false) everything older than a date.</summary>
public sealed record ArchiveLogsRequest(string LogType, DateTime OlderThanUtc);
public sealed record ArchiveResult(int Archived);

public sealed class ArchiveLogsRequestValidator : AbstractValidator<ArchiveLogsRequest>
{
    public ArchiveLogsRequestValidator()
    {
        RuleFor(x => x.LogType).Must(t => AdminService.LogTypes.Contains(t)).WithMessage($"Log type must be one of: {string.Join(", ", AdminService.LogTypes)}.");
        RuleFor(x => x.OlderThanUtc).LessThan(_ => DateTime.UtcNow.AddDays(-30)).WithMessage("Only logs older than 30 days can be archived.");
    }
}

public interface IAdminService
{
    Task<DashboardStatsDto> StatsAsync(CancellationToken ct);
    Task<PagedResult<AuditLogDto>> AuditLogsAsync(LogQuery query, CancellationToken ct);
    Task<PagedResult<RequestLogDto>> RequestLogsAsync(LogQuery query, CancellationToken ct);
    Task<PagedResult<ErrorLogDto>> ErrorLogsAsync(LogQuery query, CancellationToken ct);
    Task<PagedResult<LoginHistoryDto>> LoginHistoryAsync(LogQuery query, CancellationToken ct);
    Task<PagedResult<SystemLogDto>> SystemLogsAsync(LogQuery query, CancellationToken ct);
    Task<ArchiveResult> ArchiveLogsAsync(ArchiveLogsRequest request, CancellationToken ct);
    /// <summary>Brings back any deleted (inactive) row by type name, e.g. "faq", "review", "booking".</summary>
    Task RestoreAsync(string entityType, Guid id, CancellationToken ct);
}

public sealed class AdminService(IAppDbContext db, ICurrentUser currentUser, TimeProvider clock) : ServiceBase(db, currentUser, clock), IAdminService
{
    public static readonly string[] LogTypes = ["audit", "requests", "errors", "logins", "system"];

    public async Task<DashboardStatsDto> StatsAsync(CancellationToken ct)
    {
        var since = UtcNow.AddHours(-24);
        return new DashboardStatsDto(
            await Db.UserRoles.CountAsync(r => r.Role.Name == RoleNames.Customer, ct),
            await Db.Vendors.CountAsync(ct),
            await Db.Vendors.CountAsync(v => v.Verification == VerificationStatus.Verified, ct),
            await Db.Vendors.CountAsync(v => v.Verification == VerificationStatus.Pending, ct),
            await Db.Listings.CountAsync(l => l.Status == ListingStatus.Published, ct),
            await Db.Listings.CountAsync(l => l.Status == ListingStatus.PendingReview, ct),
            await Db.Bookings.CountAsync(b => b.Status == BookingStatus.Pending || b.Status == BookingStatus.Quoted, ct),
            await Db.Bookings.CountAsync(b => b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.InProgress, ct),
            await Db.Bookings.CountAsync(b => b.Status == BookingStatus.Completed, ct),
            await Db.Reviews.CountAsync(ct),
            await Db.Reviews.CountAsync(r => r.Status == ReviewStatus.Flagged, ct),
            await Db.ContactEnquiries.CountAsync(e => e.Status == EnquiryStatus.New, ct),
            await Db.Invoices.Where(i => i.Status == InvoiceStatus.Unpaid).SumAsync(i => (decimal?)i.Amount, ct) ?? 0,
            await Db.ErrorLogs.CountAsync(e => e.CreatedAtUtc >= since, ct),
            await Db.LoginHistory.CountAsync(l => !l.IsSuccess && l.CreatedAtUtc >= since, ct));
    }

    public Task<PagedResult<AuditLogDto>> AuditLogsAsync(LogQuery q, CancellationToken ct)
    {
        var query = Db.AuditLogs.AsNoTracking().Where(l => q.IncludeInactive || l.IsActiveStatus);
        if (q.From is { } from) query = query.Where(l => l.CreatedAtUtc >= from);
        if (q.To is { } to) query = query.Where(l => l.CreatedAtUtc <= to);
        if (q.UserId is { } uid) query = query.Where(l => l.UserId == uid);
        if (!string.IsNullOrWhiteSpace(q.EntityName)) query = query.Where(l => l.EntityName == q.EntityName);
        if (!string.IsNullOrWhiteSpace(q.EntityId)) query = query.Where(l => l.EntityId == q.EntityId);
        if (!string.IsNullOrWhiteSpace(q.CorrelationId)) query = query.Where(l => l.CorrelationId == q.CorrelationId);
        return query.OrderByDescending(l => l.Id).Select(l => new AuditLogDto(l.Id, l.UserId, l.UserEmail, l.Action, l.EntityName, l.EntityId, l.OldValues, l.NewValues,
            l.ChangedColumns, l.IpAddress, l.CorrelationId, l.CreatedAtUtc)).ToPagedAsync(q, ct);
    }

    public Task<PagedResult<RequestLogDto>> RequestLogsAsync(LogQuery q, CancellationToken ct)
    {
        var query = Db.ApiRequestLogs.AsNoTracking().Where(l => q.IncludeInactive || l.IsActiveStatus);
        if (q.From is { } from) query = query.Where(l => l.CreatedAtUtc >= from);
        if (q.To is { } to) query = query.Where(l => l.CreatedAtUtc <= to);
        if (q.UserId is { } uid) query = query.Where(l => l.UserId == uid);
        if (q.StatusCode is { } code) query = query.Where(l => l.StatusCode == code);
        if (!string.IsNullOrWhiteSpace(q.CorrelationId)) query = query.Where(l => l.CorrelationId == q.CorrelationId);
        if (!string.IsNullOrWhiteSpace(q.Search)) query = query.Where(l => l.Path.Contains(q.Search));
        return query.OrderByDescending(l => l.Id).Select(l => new RequestLogDto(l.Id, l.CorrelationId, l.Method, l.Path, l.QueryString, l.StatusCode, l.DurationMs, l.UserId, l.IpAddress, l.CreatedAtUtc))
            .ToPagedAsync(q, ct);
    }

    public Task<PagedResult<ErrorLogDto>> ErrorLogsAsync(LogQuery q, CancellationToken ct)
    {
        var query = Db.ErrorLogs.AsNoTracking().Where(l => q.IncludeInactive || l.IsActiveStatus);
        if (q.From is { } from) query = query.Where(l => l.CreatedAtUtc >= from);
        if (q.To is { } to) query = query.Where(l => l.CreatedAtUtc <= to);
        if (!string.IsNullOrWhiteSpace(q.CorrelationId)) query = query.Where(l => l.CorrelationId == q.CorrelationId);
        if (!string.IsNullOrWhiteSpace(q.Search)) query = query.Where(l => l.Message.Contains(q.Search));
        return query.OrderByDescending(l => l.Id).Select(l => new ErrorLogDto(l.Id, l.CorrelationId, l.Message, l.ExceptionType, l.StackTrace, l.Path, l.Method, l.UserId, l.IpAddress, l.CreatedAtUtc))
            .ToPagedAsync(q, ct);
    }

    public Task<PagedResult<LoginHistoryDto>> LoginHistoryAsync(LogQuery q, CancellationToken ct)
    {
        var query = Db.LoginHistory.AsNoTracking().Where(l => q.IncludeInactive || l.IsActiveStatus);
        if (q.From is { } from) query = query.Where(l => l.CreatedAtUtc >= from);
        if (q.To is { } to) query = query.Where(l => l.CreatedAtUtc <= to);
        if (q.UserId is { } uid) query = query.Where(l => l.UserId == uid);
        if (q.IsSuccess is { } ok) query = query.Where(l => l.IsSuccess == ok);
        if (!string.IsNullOrWhiteSpace(q.Search)) query = query.Where(l => l.Email.Contains(q.Search));
        return query.OrderByDescending(l => l.Id).Select(l => new LoginHistoryDto(l.Id, l.UserId, l.Email, l.IsSuccess, l.FailureReason, l.IpAddress, l.UserAgent, l.CreatedAtUtc))
            .ToPagedAsync(q, ct);
    }

    public Task<PagedResult<SystemLogDto>> SystemLogsAsync(LogQuery q, CancellationToken ct)
    {
        var query = Db.SystemLogs.AsNoTracking().Where(l => q.IncludeInactive || l.IsActiveStatus);
        if (q.From is { } from) query = query.Where(l => l.TimeStamp >= from);
        if (q.To is { } to) query = query.Where(l => l.TimeStamp <= to);
        if (!string.IsNullOrWhiteSpace(q.Level)) query = query.Where(l => l.Level == q.Level);
        if (!string.IsNullOrWhiteSpace(q.Search)) query = query.Where(l => l.Message != null && l.Message.Contains(q.Search));
        return query.OrderByDescending(l => l.Id).Select(l => new SystemLogDto(l.Id, l.Level, l.Message, l.Exception, l.TimeStamp)).ToPagedAsync(q, ct);
    }

    public async Task<ArchiveResult> ArchiveLogsAsync(ArchiveLogsRequest r, CancellationToken ct)
    {
        var before = r.OlderThanUtc;
        var count = r.LogType switch
        {
            "audit" => await Db.AuditLogs.Where(l => l.IsActiveStatus && l.CreatedAtUtc < before).ExecuteUpdateAsync(s => s.SetProperty(l => l.IsActiveStatus, false), ct),
            "requests" => await Db.ApiRequestLogs.Where(l => l.IsActiveStatus && l.CreatedAtUtc < before).ExecuteUpdateAsync(s => s.SetProperty(l => l.IsActiveStatus, false), ct),
            "errors" => await Db.ErrorLogs.Where(l => l.IsActiveStatus && l.CreatedAtUtc < before).ExecuteUpdateAsync(s => s.SetProperty(l => l.IsActiveStatus, false), ct),
            "logins" => await Db.LoginHistory.Where(l => l.IsActiveStatus && l.CreatedAtUtc < before).ExecuteUpdateAsync(s => s.SetProperty(l => l.IsActiveStatus, false), ct),
            _ => await Db.SystemLogs.Where(l => l.IsActiveStatus && l.TimeStamp < before).ExecuteUpdateAsync(s => s.SetProperty(l => l.IsActiveStatus, false), ct),
        };
        return new ArchiveResult(count);
    }
public static readonly IReadOnlyDictionary<string, Type> RestorableTypes = new Dictionary<string, Type>(StringComparer.OrdinalIgnoreCase)
    {
        ["category"] = typeof(EventCategory), ["service-type"] = typeof(ServiceType), ["vendor"] = typeof(Vendor), ["vendor-media"] = typeof(VendorMedia),
        ["listing"] = typeof(Listing), ["booking"] = typeof(Booking), ["review"] = typeof(Review), ["event"] = typeof(CustomerEvent),
        ["event-task"] = typeof(EventTask), ["event-guest"] = typeof(EventGuest), ["budget-item"] = typeof(EventBudgetItem),
        ["wishlist-item"] = typeof(WishlistItem), ["comparison"] = typeof(SavedComparison), ["conversation"] = typeof(Conversation),
        ["notification"] = typeof(Notification), ["offer"] = typeof(Offer), ["ad"] = typeof(Advertisement), ["reward"] = typeof(Reward),
        ["invoice"] = typeof(Invoice), ["enquiry"] = typeof(ContactEnquiry), ["faq"] = typeof(Faq),
    };

    public Task RestoreAsync(string entityType, Guid id, CancellationToken ct)
    {
        if (!RestorableTypes.TryGetValue(entityType, out var type))
            throw EventMngt.Application.Common.Exceptions.RequestValidationException.For("entityType", $"Unknown type. Use one of: {string.Join(", ", RestorableTypes.Keys)}.");
        var method = typeof(AdminService).GetMethod(nameof(RestoreTyped), System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.MakeGenericMethod(type);
        return (Task)method.Invoke(this, [id, ct])!;
    }

    private Task RestoreTyped<T>(Guid id, CancellationToken ct) where T : BaseEntity => RestoreAsync<T>(id, ct);
}
