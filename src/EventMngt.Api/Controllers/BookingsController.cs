using EventMngt.Application.Common.Models;
using EventMngt.Application.Features.Bookings;
using EventMngt.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventMngt.Api.Controllers;

/// <summary>
/// Quote requests and bookings: requested → quoted → accepted → in progress → completed (or declined / cancelled).
/// These are records only: no payment is taken.
/// </summary>
[Route("api/v{version:apiVersion}/bookings")]
[Authorize]
public sealed class BookingsController(IBookingService bookings) : ApiControllerBase
{
    /// <summary>Customer asks a vendor for a quote.</summary>
    [HttpPost, Authorize(Roles = RoleNames.Customer)]
    public async Task<ActionResult<ApiResponse<BookingDto>>> Create(CreateBookingRequest request, CancellationToken ct) => CreatedData(await bookings.CreateAsync(request, ct), "Quote requested.");

    /// <summary>Vendor books a date for a customer (found by name and contact number); waits for the customer to confirm.</summary>
    [HttpPost("by-vendor"), Authorize(Roles = RoleNames.Vendor)]
    public async Task<ActionResult<ApiResponse<BookingDto>>> CreateForCustomer(VendorBookingRequest request, CancellationToken ct) =>
        CreatedData(await bookings.CreateForCustomerAsync(request, ct), "Sent to the customer to confirm.");

    /// <summary>The caller's bookings (as customer, or as vendor).</summary>
    [HttpGet("mine")]
    public async Task<ActionResult<ApiResponse<PagedResult<BookingDto>>>> Mine([FromQuery] BookingQuery query, CancellationToken ct) => Success(await bookings.MineAsync(query, ct));

    [HttpGet, Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ApiResponse<PagedResult<BookingDto>>>> All([FromQuery] BookingQuery query, CancellationToken ct) => Success(await bookings.AllAsync(query, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ApiResponse<BookingDto>>> Get(Guid id, CancellationToken ct) => Success(await bookings.GetAsync(id, ct));

    [HttpPost("{id:guid}/quote"), Authorize(Roles = RoleNames.Vendor)]
    public async Task<ActionResult<ApiResponse<BookingDto>>> Quote(Guid id, SendQuoteRequest request, CancellationToken ct) => Success(await bookings.SendQuoteAsync(id, request, ct), "Quote sent.");

    [HttpPost("{id:guid}/accept"), Authorize(Roles = RoleNames.Customer)]
    public async Task<ActionResult<ApiResponse<BookingDto>>> Accept(Guid id, CancellationToken ct) => Success(await bookings.AcceptAsync(id, ct), "Booked.");

    [HttpPost("{id:guid}/decline")]
    public async Task<ActionResult<ApiResponse<BookingDto>>> Decline(Guid id, ReasonRequest request, CancellationToken ct) => Success(await bookings.DeclineAsync(id, request, ct));

    [HttpPost("{id:guid}/start"), Authorize(Roles = RoleNames.Vendor)]
    public async Task<ActionResult<ApiResponse<BookingDto>>> Start(Guid id, CancellationToken ct) => Success(await bookings.StartAsync(id, ct));

    /// <summary>Mark the job done. Only completed bookings can be reviewed.</summary>
    [HttpPost("{id:guid}/complete"), Authorize(Roles = $"{RoleNames.Vendor},{RoleNames.Admin}")]
    public async Task<ActionResult<ApiResponse<BookingDto>>> Complete(Guid id, CancellationToken ct) => Success(await bookings.CompleteAsync(id, ct));

    [HttpPost("{id:guid}/cancel")]
    public async Task<ActionResult<ApiResponse<BookingDto>>> Cancel(Guid id, ReasonRequest request, CancellationToken ct) => Success(await bookings.CancelAsync(id, request, ct));

    /// <summary>Hide a closed booking (declined, cancelled or completed).</summary>
    [HttpPost("{id:guid}/delete")]
    public async Task<ActionResult<ApiResponse<object>>> Delete(Guid id, DeleteRequest? request, CancellationToken ct)
    {
        await bookings.DeleteAsync(id, request?.Reason, ct);
        return Done(Deleted);
    }
}
