using EventMngt.Domain.Common;
using EventMngt.Domain.Entities.Catalog;
using EventMngt.Domain.Entities.Vendors;
using EventMngt.Domain.Enums;

namespace EventMngt.Domain.Entities.Listings;

/// <summary>
/// A vendor's service offer. New listings are reviewed before they go live:
/// Draft → PendingReview → Published | ChangesRequested | Rejected.
/// </summary>
public class Listing : BaseEntity
{
    public Guid VendorId { get; set; }
    public Vendor Vendor { get; set; } = null!;
    public string Slug { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public Guid ServiceTypeId { get; set; }
    public ServiceType ServiceType { get; set; } = null!;
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }
    public List<string> Gallery { get; set; } = [];
    public int? DiscountPercent { get; set; }
    public DateTime? OfferEndsAtUtc { get; set; }
    public ListingStatus Status { get; set; } = ListingStatus.Draft;
    public string? ModerationNote { get; set; }
    public string? AdminNotes { get; set; }
    public DateTime? SubmittedAtUtc { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
    public int Views { get; set; }
    public int BookingCount { get; set; }

    public ICollection<ListingPackage> Packages { get; set; } = [];
    public ICollection<ListingCategory> Categories { get; set; } = [];
    public ICollection<ListingModerationLog> ModerationHistory { get; set; } = [];

    public void Submit(DateTime nowUtc)
    {
        if (Status is not (ListingStatus.Draft or ListingStatus.ChangesRequested or ListingStatus.Rejected))
            throw new BusinessRuleException($"A listing that is {Status} cannot be submitted for review.");
        if (Packages.Count == 0) throw new BusinessRuleException("Add at least one package before submitting.");
        Status = ListingStatus.PendingReview;
        SubmittedAtUtc = nowUtc;
    }

    public void Review(ModerationAction decision, string? note, DateTime nowUtc)
    {
        if (Status != ListingStatus.PendingReview && decision != ModerationAction.Unpublished)
            throw new BusinessRuleException("Only listings waiting for review can be approved, rejected or sent back.");
        if (decision is ModerationAction.Rejected or ModerationAction.ChangesRequested && string.IsNullOrWhiteSpace(note))
            throw new BusinessRuleException("Tell the vendor what to change.");
        Status = decision switch
        {
            ModerationAction.Approved => ListingStatus.Published,
            ModerationAction.Rejected => ListingStatus.Rejected,
            ModerationAction.ChangesRequested => ListingStatus.ChangesRequested,
            ModerationAction.Unpublished => ListingStatus.Draft,
            _ => throw new BusinessRuleException("Unsupported review decision."),
        };
        ModerationNote = note;
        ReviewedAtUtc = nowUtc;
    }
}

public class ListingPackage : BaseEntity
{
    public Guid ListingId { get; set; }
    public Listing Listing { get; set; } = null!;
    public PackageTier Tier { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string? Description { get; set; }
    public List<string> Features { get; set; } = [];
}

public class ListingCategory : BaseEntity
{
    public Guid ListingId { get; set; }
    public Listing Listing { get; set; } = null!;
    public Guid CategoryId { get; set; }
    public EventCategory Category { get; set; } = null!;
}

public class ListingModerationLog : BaseEntity
{
    public Guid ListingId { get; set; }
    public Listing Listing { get; set; } = null!;
    public ModerationAction Action { get; set; }
    public string? Note { get; set; }
    public Guid? ActorUserId { get; set; }
    public string ActorName { get; set; } = string.Empty;
}
