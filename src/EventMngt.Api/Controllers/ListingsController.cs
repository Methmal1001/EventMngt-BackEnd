using EventMngt.Application.Common.Models;
using EventMngt.Application.Features.Listings;
using EventMngt.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventMngt.Api.Controllers;

/// <summary>Service listings. Vendors create and submit; admins review before anything goes public.</summary>
[Route("api/v{version:apiVersion}/listings")]
public sealed class ListingsController(IListingService listings) : ApiControllerBase
{
    /// <summary>Published listings.</summary>
    [HttpGet, AllowAnonymous]
    public async Task<ActionResult<ApiResponse<PagedResult<ListingDto>>>> Search([FromQuery] ListingQuery query, CancellationToken ct) => Success(await listings.SearchAsync(query, ct));

    [HttpGet("{idOrSlug}"), AllowAnonymous]
    public async Task<ActionResult<ApiResponse<ListingDto>>> Get(string idOrSlug, CancellationToken ct) => Success(await listings.GetAsync(idOrSlug, ct));

    [HttpGet("mine"), Authorize(Roles = RoleNames.Vendor)]
    public async Task<ActionResult<ApiResponse<PagedResult<ListingDto>>>> Mine([FromQuery] ListingQuery query, CancellationToken ct) => Success(await listings.MineAsync(query, ct));

    [HttpPost, Authorize(Roles = RoleNames.Vendor)]
    public async Task<ActionResult<ApiResponse<ListingDto>>> Create(SaveListingRequest request, CancellationToken ct) => CreatedData(await listings.CreateAsync(request, ct), "Draft saved.");

    /// <summary>Edit a listing. Editing a published listing sends it back for review.</summary>
    [HttpPut("{id:guid}"), Authorize(Roles = RoleNames.Vendor)]
    public async Task<ActionResult<ApiResponse<ListingDto>>> Update(Guid id, SaveListingRequest request, CancellationToken ct) => Success(await listings.UpdateAsync(id, request, ct));

    [HttpPost("{id:guid}/submit"), Authorize(Roles = RoleNames.Vendor)]
    public async Task<ActionResult<ApiResponse<ListingDto>>> Submit(Guid id, CancellationToken ct) => Success(await listings.SubmitAsync(id, ct), "Sent for review.");

    [HttpPost("{id:guid}/withdraw"), Authorize(Roles = RoleNames.Vendor)]
    public async Task<ActionResult<ApiResponse<ListingDto>>> Withdraw(Guid id, CancellationToken ct) => Success(await listings.WithdrawAsync(id, ct));

    [HttpGet("{id:guid}/history"), Authorize(Roles = $"{RoleNames.Vendor},{RoleNames.Admin}")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ModerationEntryDto>>>> History(Guid id, CancellationToken ct) => Success(await listings.HistoryAsync(id, ct));

    [HttpGet("moderation-queue"), Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ApiResponse<PagedResult<ListingDto>>>> Queue([FromQuery] ListingQuery query, CancellationToken ct) => Success(await listings.ModerationQueueAsync(query, ct));

    [HttpPost("{id:guid}/moderate"), Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ApiResponse<ListingDto>>> Moderate(Guid id, ModerateListingRequest request, CancellationToken ct) => Success(await listings.ModerateAsync(id, request, ct));

    [HttpPost("{id:guid}/delete"), Authorize(Roles = $"{RoleNames.Vendor},{RoleNames.Admin}")]
    public async Task<ActionResult<ApiResponse<object>>> Delete(Guid id, DeleteRequest? request, CancellationToken ct)
    {
        await listings.DeleteAsync(id, request?.Reason, ct);
        return Done(Deleted);
    }

    [HttpPost("{id:guid}/restore"), Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ApiResponse<object>>> Restore(Guid id, CancellationToken ct)
    {
        await listings.RestoreListingAsync(id, ct);
        return Done(Restored);
    }
}
