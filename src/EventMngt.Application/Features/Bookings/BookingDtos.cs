using EventMngt.Application.Common.Models;
using EventMngt.Domain.Enums;

namespace EventMngt.Application.Features.Bookings;

public sealed record BookingHistoryDto(BookingStatus Status, ActorType Actor, string? Note, DateTime CreatedAtUtc);
public sealed record QuoteDto(decimal Amount, string? Message, DateOnly ValidUntil, DateTime QuotedAtUtc, bool IsExpired);

public sealed record BookingDto(
    Guid Id, string Reference, Guid CustomerId, string CustomerName, Guid VendorId, string VendorName, string VendorSlug,
    Guid? ListingId, string? ListingTitle, PackageTier? Tier, Guid? CustomerEventId, Guid CategoryId, string CategoryName,
    DateOnly EventDate, string Location, int Guests, string? Requirements, BookingStatus Status, QuoteDto? Quote, string? CancelReason,
    bool CanReview, DateTime CreatedAtUtc, IReadOnlyList<BookingHistoryDto> History, BookingContactDto? CustomerContact);

/// <summary>The customer's contact details, shared with the vendor only once the booking is confirmed.</summary>
public sealed record BookingContactDto(string Email, string? Phone, string? Location);

public sealed record CreateBookingRequest(Guid VendorId, Guid? ListingId, PackageTier? Tier, Guid? CustomerEventId, Guid CategoryId, DateOnly EventDate, string Location, int Guests, string? Requirements);
/// <summary>
/// A vendor books a date for a customer. Only the contact number is required: it finds the customer's account
/// (the name, if given, only picks between accounts sharing a number). The booking waits for the customer's confirmation.
/// </summary>
public sealed record VendorBookingRequest(string? CustomerName, string CustomerPhone, DateOnly EventDate, Guid? CategoryId, Guid? ListingId, PackageTier? Tier,
    string? Location, int? Guests, decimal? Amount, string? Message);

public sealed record SendQuoteRequest(decimal Amount, string? Message, DateOnly ValidUntil);
public sealed record ReasonRequest(string Reason);

public sealed class BookingQuery : PageQuery
{
    public BookingStatus? Status { get; set; }
    /// <summary>"quotes" (pending/quoted/declined) or "bookings" (confirmed onwards).</summary>
    public string? Stage { get; set; }
    public Guid? VendorId { get; set; }
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
}
