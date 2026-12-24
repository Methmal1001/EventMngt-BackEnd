using EventMngt.Application.Common.Models;
using EventMngt.Application.Features.Saved;
using EventMngt.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventMngt.Api.Controllers;

/// <summary>Saved vendors (wishlist).</summary>
[Route("api/v{version:apiVersion}/wishlist")]
[Authorize(Roles = RoleNames.Customer)]
public sealed class WishlistController(ISavedService saved) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<WishlistItemDto>>>> List(CancellationToken ct) => Success(await saved.WishlistAsync(ct));

    [HttpPost("{vendorId:guid}")]
    public async Task<ActionResult<ApiResponse<WishlistToggleResult>>> Add(Guid vendorId, CancellationToken ct) => Success(await saved.AddToWishlistAsync(vendorId, ct), "Saved.");

    [HttpPost("{vendorId:guid}/delete")]
    public async Task<ActionResult<ApiResponse<object>>> Remove(Guid vendorId, CancellationToken ct)
    {
        await saved.RemoveFromWishlistAsync(vendorId, ct);
        return Done("Removed from saved vendors.");
    }
}

/// <summary>Saved vendor comparisons (2 to 4 vendors). Comparing needs a customer login.</summary>
[Route("api/v{version:apiVersion}/comparisons")]
[Authorize(Roles = RoleNames.Customer)]
public sealed class ComparisonsController(ISavedService saved) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ComparisonDto>>>> List(CancellationToken ct) => Success(await saved.ComparisonsAsync(ct));

    [HttpPost]
    public async Task<ActionResult<ApiResponse<ComparisonDto>>> Save(SaveComparisonRequest request, CancellationToken ct) => CreatedData(await saved.SaveComparisonAsync(request, ct));

    [HttpPost("{id:guid}/delete")]
    public async Task<ActionResult<ApiResponse<object>>> Delete(Guid id, DeleteRequest? request, CancellationToken ct)
    {
        await saved.DeleteComparisonAsync(id, request?.Reason, ct);
        return Done(Deleted);
    }
}
