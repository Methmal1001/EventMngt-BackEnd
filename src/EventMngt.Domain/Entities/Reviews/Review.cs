using EventMngt.Domain.Common;
using EventMngt.Domain.Entities.Bookings;
using EventMngt.Domain.Entities.Identity;
using EventMngt.Domain.Entities.Listings;
using EventMngt.Domain.Entities.Vendors;
using EventMngt.Domain.Enums;

namespace EventMngt.Domain.Entities.Reviews;

/// <summary>Reviews can only be written for a completed booking, one per booking, so every review is a verified booking review.</summary>
public class Review : BaseEntity
{
    public Guid VendorId { get; set; }
    public Vendor Vendor { get; set; } = null!;
    public Guid? ListingId { get; set; }
    public Listing? Listing { get; set; }
    public Guid CustomerId { get; set; }
    public User Customer { get; set; } = null!;
    public Guid BookingId { get; set; }
    public Booking Booking { get; set; } = null!;
    public int Rating { get; set; }
    public int QualityRating { get; set; }
    public int CommunicationRating { get; set; }
    public int ValueRating { get; set; }
    public int ProfessionalismRating { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public List<string> Photos { get; set; } = [];
    public bool Recommend { get; set; } = true;
    public DateOnly EventDate { get; set; }
    public ReviewStatus Status { get; set; } = ReviewStatus.Published;
    public string? VendorReplyBody { get; set; }
    public DateTime? VendorRepliedAtUtc { get; set; }
    public ICollection<ReviewVote> Votes { get; set; } = [];
    public ICollection<ReviewReport> Reports { get; set; } = [];
}

public class ReviewVote : BaseEntity
{
    public Guid ReviewId { get; set; }
    public Review Review { get; set; } = null!;
    public Guid UserId { get; set; }
    public bool IsHelpful { get; set; }
}

public class ReviewReport : BaseEntity
{
    public Guid ReviewId { get; set; }
    public Review Review { get; set; } = null!;
    public Guid ReporterUserId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public bool IsResolved { get; set; }
    public string? ResolutionNote { get; set; }
}
