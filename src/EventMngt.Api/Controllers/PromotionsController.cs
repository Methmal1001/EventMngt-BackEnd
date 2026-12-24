using EventMngt.Application.Common.Models;
using EventMngt.Application.Features.Promotions;
using EventMngt.Domain.Common;
using EventMngt.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventMngt.Api.Controllers;

/// <summary>Offers and discounts.</summary>
[Route("api/v{version:apiVersion}/offers")]
public sealed class OffersController(IPromotionService promotions) : ApiControllerBase
{
    /// <summary>Offers that are live today (optionally for one vendor).</summary>
    [HttpGet, AllowAnonymous]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<OfferDto>>>> Live([FromQuery] Guid? vendorId, CancellationToken ct) => Success(await promotions.LiveOffersAsync(vendorId, ct));

    [HttpGet("all"), Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ApiResponse<PagedResult<OfferDto>>>> All([FromQuery] PageQuery query, CancellationToken ct) => Success(await promotions.AllOffersAsync(query, ct));

    [HttpPost, Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ApiResponse<OfferDto>>> Create(SaveOfferRequest request, CancellationToken ct) => CreatedData(await promotions.CreateOfferAsync(request, ct));

    [HttpPut("{id:guid}"), Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ApiResponse<OfferDto>>> Update(Guid id, SaveOfferRequest request, CancellationToken ct) => Success(await promotions.UpdateOfferAsync(id, request, ct));

    [HttpPost("{id:guid}/delete"), Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ApiResponse<object>>> Delete(Guid id, DeleteRequest? request, CancellationToken ct)
    {
        await promotions.DeleteOfferAsync(id, request?.Reason, ct);
        return Done(Deleted);
    }
}

/// <summary>Sponsored placements. Always labelled as sponsored and kept apart from organic ranking.</summary>
[Route("api/v{version:apiVersion}/ads")]
public sealed class AdsController(IPromotionService promotions) : ApiControllerBase
{
    [HttpGet("live/{placement}"), AllowAnonymous]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AdDto>>>> Live(AdPlacement placement, CancellationToken ct) => Success(await promotions.LiveAdsAsync(placement, ct));

    [HttpGet, Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ApiResponse<PagedResult<AdDto>>>> All([FromQuery] AdQuery query, CancellationToken ct) => Success(await promotions.AllAdsAsync(query, ct));

    [HttpGet("mine"), Authorize(Roles = RoleNames.Vendor)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AdDto>>>> Mine(CancellationToken ct) => Success(await promotions.MyAdsAsync(ct));

    /// <summary>Vendors' ads start as pending until an admin approves them.</summary>
    [HttpPost, Authorize(Roles = $"{RoleNames.Vendor},{RoleNames.Admin}")]
    public async Task<ActionResult<ApiResponse<AdDto>>> Create(SaveAdRequest request, CancellationToken ct) => CreatedData(await promotions.CreateAdAsync(request, ct));

    [HttpPut("{id:guid}"), Authorize(Roles = $"{RoleNames.Vendor},{RoleNames.Admin}")]
    public async Task<ActionResult<ApiResponse<AdDto>>> Update(Guid id, SaveAdRequest request, CancellationToken ct) => Success(await promotions.UpdateAdAsync(id, request, ct));

    [HttpPost("{id:guid}/status"), Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ApiResponse<AdDto>>> SetStatus(Guid id, SetAdStatusRequest request, CancellationToken ct) => Success(await promotions.SetAdStatusAsync(id, request, ct));

    [HttpPost("{id:guid}/impression"), AllowAnonymous]
    public async Task<ActionResult<ApiResponse<object>>> Impression(Guid id, CancellationToken ct)
    {
        await promotions.TrackAsync(id, click: false, ct);
        return Done("Counted.");
    }

    [HttpPost("{id:guid}/click"), AllowAnonymous]
    public async Task<ActionResult<ApiResponse<object>>> Click(Guid id, CancellationToken ct)
    {
        await promotions.TrackAsync(id, click: true, ct);
        return Done("Counted.");
    }

    [HttpPost("{id:guid}/delete"), Authorize(Roles = $"{RoleNames.Vendor},{RoleNames.Admin}")]
    public async Task<ActionResult<ApiResponse<object>>> Delete(Guid id, DeleteRequest? request, CancellationToken ct)
    {
        await promotions.DeleteAdAsync(id, request?.Reason, ct);
        return Done(Deleted);
    }
}
