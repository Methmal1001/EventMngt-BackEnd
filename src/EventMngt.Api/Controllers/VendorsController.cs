using EventMngt.Application.Common.Exceptions;
using EventMngt.Application.Common.Models;
using EventMngt.Application.Features.Billing;
using EventMngt.Application.Features.Vendors;
using EventMngt.Domain.Common;
using EventMngt.Domain.Enums;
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
public sealed class MyVendorController(IVendorService vendors, IInvoiceService invoices) : ApiControllerBase
{
    /// <summary>Choose a plan. Free starts at once. A paid plan issues an unpaid invoice and starts only when an admin approves the payment proof (POST /payments).</summary>
    [HttpPost("membership")]
    public async Task<ActionResult<ApiResponse<ChangePlanResult>>> ChangePlan(ChangePlanRequest request, CancellationToken ct)
    {
        var result = await invoices.ChangeMyPlanAsync(request, ct);
        return Success(result, result.PaymentRequired ? "Invoice issued. Upload your payment proof to start the new plan." : "Plan updated.");
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<MyVendorDto>>> Get(CancellationToken ct) => Success(await vendors.MineAsync(ct));

    /// <summary>
    /// Create the business profile. With a paid plan (?plan=pro or premium, &amp;billingCycle=monthly or yearly) the profile is created hidden,
    /// with an unpaid invoice, and goes live only when an admin approves the payment proof.
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<ApiResponse<MyVendorDto>>> Create(SaveVendorRequest request, CancellationToken ct,
        [FromQuery] MembershipPlan plan = MembershipPlan.Free, [FromQuery] BillingCycle billingCycle = BillingCycle.Monthly)
    {
        if (plan != MembershipPlan.Free && billingCycle is not (BillingCycle.Monthly or BillingCycle.Yearly))
            throw RequestValidationException.For("billingCycle", "Choose monthly or yearly billing.");
        var created = await vendors.CreateMineAsync(request, awaitingPayment: plan != MembershipPlan.Free, ct);
        if (plan == MembershipPlan.Free) return CreatedData(created);
        await invoices.ChangeMyPlanAsync(new ChangePlanRequest(plan, billingCycle), ct);
        return CreatedData(created, "Profile saved. It goes live once your payment proof is approved.");
    }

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

    /// <summary>Set the display order of photos and videos.</summary>
    [HttpPut("media/order")]
    public async Task<ActionResult<ApiResponse<object>>> ReorderMedia(ReorderMediaRequest request, CancellationToken ct)
    {
        await vendors.ReorderMediaAsync(request, ct);
        return Done("Order saved.");
    }

    /// <summary>Replace the vendor's FAQ list.</summary>
    [HttpPut("faqs")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<VendorFaqDto>>>> SaveFaqs(SaveVendorFaqsRequest request, CancellationToken ct) => Success(await vendors.SaveFaqsAsync(request, ct));

    /// <summary>Replace the vendor's booked-out dates.</summary>
    [HttpPut("unavailable-dates")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<DateOnly>>>> SetDates(SetUnavailableDatesRequest request, CancellationToken ct) => Success(await vendors.SetUnavailableDatesAsync(request, ct));
}
