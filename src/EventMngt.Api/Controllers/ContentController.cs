using EventMngt.Application.Common.Models;
using EventMngt.Application.Features.Content;
using EventMngt.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace EventMngt.Api.Controllers;

/// <summary>Help-centre FAQs.</summary>
[Route("api/v{version:apiVersion}/faqs")]
public sealed class FaqsController(IContentService content) : ApiControllerBase
{
    [HttpGet, AllowAnonymous]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<FaqDto>>>> List(CancellationToken ct) => Success(await content.FaqsAsync(ct));

    [HttpPost, Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ApiResponse<FaqDto>>> Create(SaveFaqRequest request, CancellationToken ct) => CreatedData(await content.CreateFaqAsync(request, ct));

    [HttpPut("{id:guid}"), Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ApiResponse<FaqDto>>> Update(Guid id, SaveFaqRequest request, CancellationToken ct) => Success(await content.UpdateFaqAsync(id, request, ct));

    [HttpPost("{id:guid}/delete"), Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ApiResponse<object>>> Delete(Guid id, DeleteRequest? request, CancellationToken ct)
    {
        await content.DeleteFaqAsync(id, request?.Reason, ct);
        return Done(Deleted);
    }
}

/// <summary>Site settings. Anyone can read the public ones; admins read and change all.</summary>
[Route("api/v{version:apiVersion}/settings")]
public sealed class SettingsController(IContentService content) : ApiControllerBase
{
    [HttpGet, AllowAnonymous]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<SettingDto>>>> List(CancellationToken ct) => Success(await content.SettingsAsync(!User.IsInRole(RoleNames.Admin), ct));

    [HttpPut("{key}"), Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ApiResponse<SettingDto>>> Update(string key, UpdateSettingRequest request, CancellationToken ct) => Success(await content.UpdateSettingAsync(key, request, ct));
}

/// <summary>Contact-form enquiries.</summary>
[Route("api/v{version:apiVersion}/enquiries")]
public sealed class EnquiriesController(IContentService content) : ApiControllerBase
{
    /// <summary>Send a contact-form message (rate limited).</summary>
    [HttpPost, AllowAnonymous, EnableRateLimiting(RateLimits.Forms)]
    public async Task<ActionResult<ApiResponse<Guid>>> Create(CreateEnquiryRequest request, CancellationToken ct) => CreatedData(await content.CreateEnquiryAsync(request, ct), "Thanks, we'll get back to you soon.");

    [HttpGet, Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ApiResponse<PagedResult<EnquiryDto>>>> List([FromQuery] EnquiryQuery query, CancellationToken ct) => Success(await content.EnquiriesAsync(query, ct));

    [HttpPut("{id:guid}"), Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ApiResponse<EnquiryDto>>> Update(Guid id, UpdateEnquiryRequest request, CancellationToken ct) => Success(await content.UpdateEnquiryAsync(id, request, ct));

    [HttpPost("{id:guid}/delete"), Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ApiResponse<object>>> Delete(Guid id, DeleteRequest? request, CancellationToken ct)
    {
        await content.DeleteEnquiryAsync(id, request?.Reason, ct);
        return Done(Deleted);
    }
}
