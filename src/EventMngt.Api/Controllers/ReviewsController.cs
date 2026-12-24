using EventMngt.Application.Common.Models;
using EventMngt.Application.Features.Reviews;
using EventMngt.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventMngt.Api.Controllers;

/// <summary>Verified reviews: only a customer with a completed booking can review, once per booking.</summary>
[Route("api/v{version:apiVersion}/reviews")]
public sealed class ReviewsController(IReviewService reviews) : ApiControllerBase
{
    [HttpGet("vendor/{vendorId:guid}"), AllowAnonymous]
    public async Task<ActionResult<ApiResponse<VendorReviewsDto>>> ForVendor(Guid vendorId, [FromQuery] ReviewQuery query, CancellationToken ct) => Success(await reviews.ForVendorAsync(vendorId, query, ct));

    [HttpGet("mine"), Authorize]
    public async Task<ActionResult<ApiResponse<PagedResult<ReviewDto>>>> Mine([FromQuery] PageQuery query, CancellationToken ct) => Success(await reviews.MineAsync(query, ct));

    [HttpPost, Authorize(Roles = RoleNames.Customer)]
    public async Task<ActionResult<ApiResponse<ReviewDto>>> Create(CreateReviewRequest request, CancellationToken ct) => CreatedData(await reviews.CreateAsync(request, ct), "Thanks for your review.");

    [HttpPost("{id:guid}/vote"), Authorize]
    public async Task<ActionResult<ApiResponse<object>>> Vote(Guid id, VoteReviewRequest request, CancellationToken ct)
    {
        await reviews.VoteAsync(id, request, ct);
        return Done("Thanks for your feedback.");
    }

    [HttpPost("{id:guid}/report"), Authorize]
    public async Task<ActionResult<ApiResponse<object>>> Report(Guid id, ReportReviewRequest request, CancellationToken ct)
    {
        await reviews.ReportAsync(id, request, ct);
        return Done("Reported. Our team will take a look.");
    }

    [HttpPost("{id:guid}/reply"), Authorize(Roles = RoleNames.Vendor)]
    public async Task<ActionResult<ApiResponse<ReviewDto>>> Reply(Guid id, ReplyReviewRequest request, CancellationToken ct) => Success(await reviews.ReplyAsync(id, request, ct));

    [HttpGet, Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ApiResponse<PagedResult<ReviewDto>>>> AdminList([FromQuery] ReviewQuery query, CancellationToken ct) => Success(await reviews.AdminListAsync(query, ct));

    [HttpPost("{id:guid}/moderate"), Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ApiResponse<ReviewDto>>> Moderate(Guid id, ModerateReviewRequest request, CancellationToken ct) => Success(await reviews.ModerateAsync(id, request, ct));

    [HttpPost("{id:guid}/delete"), Authorize]
    public async Task<ActionResult<ApiResponse<object>>> Delete(Guid id, DeleteRequest? request, CancellationToken ct)
    {
        await reviews.DeleteAsync(id, request?.Reason, ct);
        return Done(Deleted);
    }
}
