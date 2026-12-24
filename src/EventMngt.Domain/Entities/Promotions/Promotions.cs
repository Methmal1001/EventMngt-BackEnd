using EventMngt.Domain.Common;
using EventMngt.Domain.Entities.Listings;
using EventMngt.Domain.Entities.Vendors;
using EventMngt.Domain.Enums;

namespace EventMngt.Domain.Entities.Promotions;

public class Offer : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public Guid? VendorId { get; set; }
    public Vendor? Vendor { get; set; }
    public Guid? ListingId { get; set; }
    public Listing? Listing { get; set; }
    public int DiscountPercent { get; set; }
    public string? Code { get; set; }
    public string? ImageUrl { get; set; }
    public DateTime StartsAtUtc { get; set; }
    public DateTime EndsAtUtc { get; set; }
    public bool IsSeasonal { get; set; }
}

/// <summary>Paid placement. Always labelled as sponsored and kept separate from organic search ranking.</summary>
public class Advertisement : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string? Subtitle { get; set; }
    public string? ImageUrl { get; set; }
    public AdPlacement Placement { get; set; }
    public Guid? VendorId { get; set; }
    public Vendor? Vendor { get; set; }
    public string? Link { get; set; }
    public string? CallToAction { get; set; }
    public DateTime StartsAtUtc { get; set; }
    public DateTime EndsAtUtc { get; set; }
    public AdStatus Status { get; set; } = AdStatus.Pending;
    public int Impressions { get; set; }
    public int Clicks { get; set; }
}
