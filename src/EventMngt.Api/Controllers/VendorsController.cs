using EventMngt.Application.Common.Models;
using EventMngt.Application.Features.Vendors;
using EventMngt.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventMngt.Api.Controllers;

/// <summary>Public vendor directory. Ranking is organic (ratings and verification), never paid.</summary>
[Route("api/v{version:apiVersion}/vendors")]
public sealed class VendorsController(IVendorService vendors) : ApiControllerBase
{
    [HttpGet, AllowAnonymous]
    public async Task<ActionResult<ApiResponse<PagedResult<VendorSummaryDto>>>> Search([FromQuery] VendorQuery query, CancellationToken ct) => Success(await vendors.SearchAsync(query, ct));

    [HttpGet("{idOrSlug}"), AllowAnonymous]
    public async Task<ActionResult<ApiResponse<VendorDetailDto>>> Get(string idOrSlug, CancellationToken ct) => Success(await vendors.GetAsync(idOrSlug, ct));

    /// <summary>Count a profile view.</summary>
    [HttpPost("{id:guid}/view"), AllowAnonymous]
    public async Task<ActionResult<ApiResponse<object>>> View(Guid id, CancellationToken ct)
    {
        await vendors.RecordViewAsync(id, ct);
        return Done("Counted.");
    }
}

/// <summary>The signed-in vendor's own business profile.</summary>
[Route("api/v{version:apiVersion}/vendor/profile")]
[Authorize(Roles = RoleNames.Vendor)]
public sealed class MyVendorController(IVendorService vendors) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<MyVendorDto>>> Get(CancellationToken ct) => Success(await vendors.MineAsync(ct));

    [HttpPost]
    public async Task<ActionResult<ApiResponse<MyVendorDto>>> Create(SaveVendorRequest request, CancellationToken ct) => CreatedData(await vendors.CreateMineAsync(request, ct));

    [HttpPut]
    public async Task<ActionResult<ApiResponse<MyVendorDto>>> Update(SaveVendorRequest request, CancellationToken ct) => Success(await vendors.UpdateMineAsync(request, ct), "Profile saved.");

    /// <summary>Ask an admin to verify the business (checked by a person, never automatic).</summary>
    [HttpPost("verification-request")]
    public async Task<ActionResult<ApiResponse<MyVendorDto>>> RequestVerification(CancellationToken ct) => Success(await vendors.RequestVerificationAsync(ct), "Verification requested.");

    /// <summary>Add a photo or video (up to 40 images and 4 videos of 60 seconds or less). Upload the file first with POST /uploads.</summary>
    [HttpPost("media")]
    public async Task<ActionResult<ApiResponse<VendorMediaDto>>> AddMedia(AddMediaRequest request, CancellationToken ct) => CreatedData(await vendors.AddMediaAsync(request, ct));

    [HttpPost("media/{mediaId:guid}/delete")]
    public async Task<ActionResult<ApiResponse<object>>> DeleteMedia(Guid mediaId, DeleteRequest? request, CancellationToken ct)
    {
        await vendors.DeleteMediaAsync(mediaId, request?.Reason, ct);
        return Done(Deleted);
    }

    /// <summary>Replace the vendor's FAQ list.</summary>
    [HttpPut("faqs")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<VendorFaqDto>>>> SaveFaqs(SaveVendorFaqsRequest request, CancellationToken ct) => Success(await vendors.SaveFaqsAsync(request, ct));

    /// <summary>Replace the vendor's booked-out dates.</summary>
    [HttpPut("unavailable-dates")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<DateOnly>>>> SetDates(SetUnavailableDatesRequest request, CancellationToken ct) => Success(await vendors.SetUnavailableDatesAsync(request, ct));
}
