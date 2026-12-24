using EventMngt.Domain.Common;
using EventMngt.Domain.Entities.Catalog;
using EventMngt.Domain.Entities.Identity;
using EventMngt.Domain.Entities.Listings;
using EventMngt.Domain.Enums;

namespace EventMngt.Domain.Entities.Vendors;

public class Vendor : BaseEntity
{
    public Guid OwnerUserId { get; set; }
    public User Owner { get; set; } = null!;
    public string Slug { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Tagline { get; set; }
    public string? Description { get; set; }
    public string? LogoUrl { get; set; }
    public string? CoverUrl { get; set; }
    public Guid ServiceTypeId { get; set; }
    public ServiceType ServiceType { get; set; } = null!;
    public List<string> Specialities { get; set; } = [];
    public string District { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Website { get; set; }
    public string? InstagramUrl { get; set; }
    public string? FacebookUrl { get; set; }
    public string? YoutubeUrl { get; set; }
    public int YearsExperience { get; set; }
    public string? RegistrationNo { get; set; }
    public string? OpeningHours { get; set; }
    public List<string> ServiceAreas { get; set; } = [];
    public VerificationStatus Verification { get; set; } = VerificationStatus.Unverified;
    public string? VerificationNote { get; set; }
    /// <summary>Paid plan. Never used for organic ranking: paid placement is only through advertisements.</summary>
    public MembershipPlan Membership { get; set; } = MembershipPlan.Free;
    public bool IsFeatured { get; set; }
    public int ResponseHours { get; set; } = 24;
    public int ProfileViews { get; set; }
    public AccountStatus Status { get; set; } = AccountStatus.Active;

    public ICollection<VendorCategory> Categories { get; set; } = [];
    public ICollection<VendorMedia> Media { get; set; } = [];
    public ICollection<VendorFaq> Faqs { get; set; } = [];
    public ICollection<VendorUnavailableDate> UnavailableDates { get; set; } = [];
    public ICollection<Listing> Listings { get; set; } = [];
}

public class VendorCategory : BaseEntity
{
    public Guid VendorId { get; set; }
    public Vendor Vendor { get; set; } = null!;
    public Guid CategoryId { get; set; }
    public EventCategory Category { get; set; } = null!;
}

public class VendorMedia : BaseEntity
{
    public Guid VendorId { get; set; }
    public Vendor Vendor { get; set; } = null!;
    public MediaType MediaType { get; set; }
    public string Url { get; set; } = string.Empty;
    public string? ThumbnailUrl { get; set; }
    public string? Title { get; set; }
    public int? DurationSeconds { get; set; }
    public int SortOrder { get; set; }
}

public class VendorFaq : BaseEntity
{
    public Guid VendorId { get; set; }
    public Vendor Vendor { get; set; } = null!;
    public string Question { get; set; } = string.Empty;
    public string Answer { get; set; } = string.Empty;
    public int SortOrder { get; set; }
}

public class VendorUnavailableDate : BaseEntity
{
    public Guid VendorId { get; set; }
    public Vendor Vendor { get; set; } = null!;
    public DateOnly Date { get; set; }
    public string? Note { get; set; }
}
