using EventMngt.Domain.Common;
using EventMngt.Domain.Entities.Catalog;
using EventMngt.Domain.Entities.Identity;
using EventMngt.Domain.Entities.Listings;
using EventMngt.Domain.Entities.Planning;
using EventMngt.Domain.Entities.Vendors;
using EventMngt.Domain.Enums;

namespace EventMngt.Domain.Entities.Bookings;

/// <summary>
/// A quote request that can become a booking. No real payments are taken.
/// Pending → Quoted → Confirmed → InProgress → Completed; Declined / Cancelled end it.
/// </summary>
public class Booking : BaseEntity
{
    public string Reference { get; set; } = string.Empty;
    public Guid CustomerId { get; set; }
    public User Customer { get; set; } = null!;
    public Guid VendorId { get; set; }
    public Vendor Vendor { get; set; } = null!;
    public Guid? ListingId { get; set; }
    public Listing? Listing { get; set; }
    public PackageTier? Tier { get; set; }
    public Guid? CustomerEventId { get; set; }
    public CustomerEvent? CustomerEvent { get; set; }
    public Guid CategoryId { get; set; }
    public EventCategory Category { get; set; } = null!;
    public DateOnly EventDate { get; set; }
    public string Location { get; set; } = string.Empty;
    public int Guests { get; set; }
    public string? Requirements { get; set; }
    public BookingStatus Status { get; set; } = BookingStatus.Pending;
    public decimal? QuoteAmount { get; set; }
    public string? QuoteMessage { get; set; }
    public DateOnly? QuoteValidUntil { get; set; }
    public DateTime? QuotedAtUtc { get; set; }
    public string? CancelReason { get; set; }
    public ICollection<BookingStatusHistory> StatusHistory { get; set; } = [];

    public bool IsQuoteExpired(DateOnly today) => QuoteValidUntil.HasValue && QuoteValidUntil.Value < today;

    private void Move(BookingStatus to, ActorType actor, Guid? actorId, string? note, DateTime nowUtc)
    {
        Status = to;
        StatusHistory.Add(new BookingStatusHistory { BookingId = Id, Status = to, Actor = actor, ActorUserId = actorId, Note = note, CreatedAtUtc = nowUtc });
    }

    public void SendQuote(decimal amount, string? message, DateOnly validUntil, Guid vendorUserId, DateTime nowUtc)
    {
        if (Status is not (BookingStatus.Pending or BookingStatus.Quoted)) throw new BusinessRuleException("A quote can only be sent for an open request.");
        if (amount <= 0) throw new BusinessRuleException("The quote amount must be greater than zero.");
        if (validUntil < DateOnly.FromDateTime(nowUtc)) throw new BusinessRuleException("The quote must be valid until a future date.");
        QuoteAmount = amount;
        QuoteMessage = message;
        QuoteValidUntil = validUntil;
        QuotedAtUtc = nowUtc;
        Move(BookingStatus.Quoted, ActorType.Vendor, vendorUserId, "Quote sent", nowUtc);
    }

    /// <summary>
    /// The vendor books a date for a customer directly (no quote request). It waits as a quote
    /// until the customer confirms it, so the date isn't reserved before then.
    /// </summary>
    public void ProposeByVendor(decimal? amount, string? message, DateOnly validUntil, Guid vendorUserId, DateTime nowUtc)
    {
        if (Status != BookingStatus.Pending || StatusHistory.Count > 0) throw new BusinessRuleException("Only a new booking can be proposed.");
        if (amount is <= 0) throw new BusinessRuleException("The price must be greater than zero.");
        QuoteAmount = amount;
        QuoteMessage = message;
        QuoteValidUntil = validUntil;
        QuotedAtUtc = nowUtc;
        Move(BookingStatus.Quoted, ActorType.Vendor, vendorUserId, "Booked by the vendor, waiting for the customer to confirm", nowUtc);
    }

    /// <summary>True when the vendor started this booking (it never was a customer's quote request).</summary>
    public bool IsVendorProposal => StatusHistory.Count > 0 && StatusHistory.All(h => h.Status != BookingStatus.Pending);

    public void AcceptQuote(Guid customerId, DateTime nowUtc)
    {
        if (Status != BookingStatus.Quoted) throw new BusinessRuleException("There is no quote to accept.");
        if (IsQuoteExpired(DateOnly.FromDateTime(nowUtc))) throw new BusinessRuleException("This quote has expired. Ask the vendor for an updated quote.");
        Move(BookingStatus.Confirmed, ActorType.Customer, customerId, "Quote accepted", nowUtc);
    }

    public void DeclineQuote(Guid customerId, string? reason, DateTime nowUtc)
    {
        if (Status != BookingStatus.Quoted) throw new BusinessRuleException("There is no quote to decline.");
        CancelReason = reason;
        Move(BookingStatus.Declined, ActorType.Customer, customerId, reason, nowUtc);
    }

    public void Start(Guid vendorUserId, DateTime nowUtc)
    {
        if (Status != BookingStatus.Confirmed) throw new BusinessRuleException("Only confirmed bookings can be started.");
        Move(BookingStatus.InProgress, ActorType.Vendor, vendorUserId, "Work started", nowUtc);
    }

    public void Complete(Guid vendorUserId, DateTime nowUtc)
    {
        if (Status is not (BookingStatus.Confirmed or BookingStatus.InProgress)) throw new BusinessRuleException("Only confirmed or in-progress bookings can be completed.");
        Move(BookingStatus.Completed, ActorType.Vendor, vendorUserId, "Booking completed", nowUtc);
    }

    public void Cancel(ActorType by, Guid actorId, string reason, DateTime nowUtc)
    {
        if (Status is BookingStatus.Completed or BookingStatus.Cancelled or BookingStatus.Declined) throw new BusinessRuleException("This booking is already closed.");
        if (string.IsNullOrWhiteSpace(reason)) throw new BusinessRuleException("Give a reason for cancelling.");
        CancelReason = reason;
        Move(BookingStatus.Cancelled, by, actorId, reason, nowUtc);
    }
}

public class BookingStatusHistory : BaseEntity
{
    public Guid BookingId { get; set; }
    public Booking Booking { get; set; } = null!;
    public BookingStatus Status { get; set; }
    public ActorType Actor { get; set; }
    public Guid? ActorUserId { get; set; }
    public string? Note { get; set; }
}
