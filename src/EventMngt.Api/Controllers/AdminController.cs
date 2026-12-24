using EventMngt.Application.Common.Models;
using EventMngt.Application.Features.Admin;
using EventMngt.Application.Features.Users;
using EventMngt.Application.Features.Vendors;
using EventMngt.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventMngt.Api.Controllers;

/// <summary>Admin dashboard, logs and the generic restore.</summary>
[Route("api/v{version:apiVersion}/admin")]
[Authorize(Roles = RoleNames.Admin)]
public sealed class AdminController(IAdminService admin) : ApiControllerBase
{
    [HttpGet("stats")]
    public async Task<ActionResult<ApiResponse<DashboardStatsDto>>> Stats(CancellationToken ct) => Success(await admin.StatsAsync(ct));

    /// <summary>Every create, update, delete and restore, with old and new values (secrets masked).</summary>
    [HttpGet("logs/audit")]
    public async Task<ActionResult<ApiResponse<PagedResult<AuditLogDto>>>> Audit([FromQuery] LogQuery query, CancellationToken ct) => Success(await admin.AuditLogsAsync(query, ct));

    [HttpGet("logs/requests")]
    public async Task<ActionResult<ApiResponse<PagedResult<RequestLogDto>>>> Requests([FromQuery] LogQuery query, CancellationToken ct) => Success(await admin.RequestLogsAsync(query, ct));

    [HttpGet("logs/errors")]
    public async Task<ActionResult<ApiResponse<PagedResult<ErrorLogDto>>>> Errors([FromQuery] LogQuery query, CancellationToken ct) => Success(await admin.ErrorLogsAsync(query, ct));

    [HttpGet("logs/logins")]
    public async Task<ActionResult<ApiResponse<PagedResult<LoginHistoryDto>>>> Logins([FromQuery] LogQuery query, CancellationToken ct) => Success(await admin.LoginHistoryAsync(query, ct));

    [HttpGet("logs/system")]
    public async Task<ActionResult<ApiResponse<PagedResult<SystemLogDto>>>> System([FromQuery] LogQuery query, CancellationToken ct) => Success(await admin.SystemLogsAsync(query, ct));

    /// <summary>Archive (deactivate) log rows older than a date. Rows are kept in the database.</summary>
    [HttpPost("logs/archive")]
    public async Task<ActionResult<ApiResponse<ArchiveResult>>> Archive(ArchiveLogsRequest request, CancellationToken ct) => Success(await admin.ArchiveLogsAsync(request, ct));

    /// <summary>Restore any deleted row. Types: category, service-type, vendor, vendor-media, listing, booking, review, event, event-task, event-guest, budget-item, wishlist-item, comparison, conversation, notification, offer, ad, reward, invoice, enquiry, faq.</summary>
    [HttpPost("restore/{entityType}/{id:guid}")]
    public async Task<ActionResult<ApiResponse<object>>> Restore(string entityType, Guid id, CancellationToken ct)
    {
        await admin.RestoreAsync(entityType, id, ct);
        return Done(Restored);
    }
}

/// <summary>Admin user management.</summary>
[Route("api/v{version:apiVersion}/admin/users")]
[Authorize(Roles = RoleNames.Admin)]
public sealed class AdminUsersController(IUserService users) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<AdminUserDto>>>> List([FromQuery] UserQuery query, CancellationToken ct) => Success(await users.ListAsync(query, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ApiResponse<AdminUserDto>>> Get(Guid id, CancellationToken ct) => Success(await users.GetAsync(id, ct));

    [HttpPost("{id:guid}/status")]
    public async Task<ActionResult<ApiResponse<AdminUserDto>>> Status(Guid id, SetUserStatusRequest request, CancellationToken ct) => Success(await users.SetStatusAsync(id, request, ct));

    [HttpPut("{id:guid}/roles")]
    public async Task<ActionResult<ApiResponse<AdminUserDto>>> Roles(Guid id, SetUserRolesRequest request, CancellationToken ct) => Success(await users.SetRolesAsync(id, request, ct));

    [HttpPost("{id:guid}/unlock")]
    public async Task<ActionResult<ApiResponse<object>>> Unlock(Guid id, CancellationToken ct)
    {
        await users.UnlockAsync(id, ct);
        return Done("Unlocked.");
    }

    [HttpPost("{id:guid}/delete")]
    public async Task<ActionResult<ApiResponse<object>>> Delete(Guid id, DeleteRequest? request, CancellationToken ct)
    {
        await users.DeleteAsync(id, request?.Reason, ct);
        return Done(Deleted);
    }

    [HttpPost("{id:guid}/restore")]
    public async Task<ActionResult<ApiResponse<object>>> Restore(Guid id, CancellationToken ct)
    {
        await users.RestoreUserAsync(id, ct);
        return Done(Restored);
    }
}

/// <summary>Admin vendor management: verification, featuring and status.</summary>
[Route("api/v{version:apiVersion}/admin/vendors")]
[Authorize(Roles = RoleNames.Admin)]
public sealed class AdminVendorsController(IVendorService vendors) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<AdminVendorDto>>>> List([FromQuery] VendorQuery query, CancellationToken ct) => Success(await vendors.AdminListAsync(query, ct));

    [HttpPost("{id:guid}/verification")]
    public async Task<ActionResult<ApiResponse<object>>> Verification(Guid id, VerificationDecisionRequest request, CancellationToken ct)
    {
        await vendors.DecideVerificationAsync(id, request, ct);
        return Done("Verification updated.");
    }

    [HttpPost("{id:guid}/featured")]
    public async Task<ActionResult<ApiResponse<object>>> Featured(Guid id, SetFeaturedRequest request, CancellationToken ct)
    {
        await vendors.SetFeaturedAsync(id, request, ct);
        return Done("Updated.");
    }

    [HttpPost("{id:guid}/status")]
    public async Task<ActionResult<ApiResponse<object>>> Status(Guid id, SetVendorStatusRequest request, CancellationToken ct)
    {
        await vendors.SetStatusAsync(id, request, ct);
        return Done("Status updated.");
    }

    [HttpPost("{id:guid}/delete")]
    public async Task<ActionResult<ApiResponse<object>>> Delete(Guid id, DeleteRequest? request, CancellationToken ct)
    {
        await vendors.DeleteAsync(id, request?.Reason, ct);
        return Done(Deleted);
    }

    [HttpPost("{id:guid}/restore")]
    public async Task<ActionResult<ApiResponse<object>>> Restore(Guid id, CancellationToken ct)
    {
        await vendors.RestoreVendorAsync(id, ct);
        return Done(Restored);
    }
}
