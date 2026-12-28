using EventMngt.Application.Common.Models;
using EventMngt.Domain.Enums;

namespace EventMngt.Application.Features.Vendors;

public sealed record NamedRef(Guid Id, string Slug, string Name);

public sealed record VendorSummaryDto(
    Guid Id, string Slug, string Name, string? Tagline, string? LogoUrl, string? CoverUrl, NamedRef ServiceType, string District,
    double Rating, int ReviewCount, decimal? StartingPrice, int? MaxDiscountPercent, bool IsVerified, int YearsExperience,
    IReadOnlyList<string> Specialities, IReadOnlyList<Guid> CategoryIds,
    bool IsFeatured, MembershipPlan Membership, int ProfileViews, int ResponseHours, DateTime CreatedAtUtc);

public sealed record VendorMediaDto(Guid Id, MediaType MediaType, string Url, string? ThumbnailUrl, string? Title, int? DurationSeconds, int SortOrder);
public sealed record VendorFaqDto(Guid Id, string Question, string Answer, int SortOrder);
public sealed record SubRatingsDto(double Quality, double Communication, double Value, double Professionalism);
public sealed record ListingCardDto(Guid Id, string Slug, string Title, string? ImageUrl, decimal? StartingPrice, int? DiscountPercent, ListingStatus Status);

public sealed record VendorDetailDto(
    VendorSummaryDto Summary, string? Description, string? Address, string? Phone, string? Email, string? Website,
    string? InstagramUrl, string? FacebookUrl, string? YoutubeUrl, string? OpeningHours, IReadOnlyList<string> ServiceAreas,
    int ResponseHours, IReadOnlyList<VendorMediaDto> Media, IReadOnlyList<VendorFaqDto> Faqs, IReadOnlyList<DateOnly> UnavailableDates,
    IReadOnlyList<ListingCardDto> Listings, SubRatingsDto SubRatings, IReadOnlyDictionary<int, int> RatingBreakdown);

/// <summary>What the vendor sees about their own business (includes private fields).</summary>
public sealed record MyVendorDto(VendorDetailDto Profile, VerificationStatus Verification, string? VerificationNote, MembershipPlan Membership,
    AccountStatus Status, int ProfileViews, string? RegistrationNo, int CompletenessPercent, IReadOnlyList<string> Missing);

public sealed record SaveVendorRequest(
    string Name, string? Tagline, string? Description, string? LogoUrl, string? CoverUrl, Guid ServiceTypeId, List<Guid> CategoryIds,
    List<string>? Specialities, string District, string? Address, string? Phone, string? Email, string? Website,
    string? InstagramUrl, string? FacebookUrl, string? YoutubeUrl, int YearsExperience, string? RegistrationNo, string? OpeningHours,
    List<string>? ServiceAreas, int ResponseHours);

public sealed record AddMediaRequest(MediaType MediaType, string Url, string? ThumbnailUrl, string? Title, int? DurationSeconds);
public sealed record SaveFaqItem(string Question, string Answer);
public sealed record SaveVendorFaqsRequest(List<SaveFaqItem> Faqs);
public sealed record ReorderMediaRequest(List<Guid> MediaIds);
public sealed record SetUnavailableDatesRequest(List<DateOnly> Dates);

public sealed record VerificationDecisionRequest(VerificationStatus Status, string? Note);
public sealed record SetFeaturedRequest(bool IsFeatured);
public sealed record SetVendorStatusRequest(AccountStatus Status, string? Reason);
public sealed record AdminVendorDto(Guid Id, string Slug, string Name, string OwnerEmail, string ServiceType, string District, VerificationStatus Verification,
    MembershipPlan Membership, bool IsFeatured, AccountStatus Status, bool IsActiveStatus, DateTime CreatedAtUtc);

public sealed class VendorQuery : PageQuery
{
    public string? Service { get; set; }
    public string? Category { get; set; }
    public string? District { get; set; }
    public string? Speciality { get; set; }
    public double? MinRating { get; set; }
    public decimal? MaxPrice { get; set; }
    public bool VerifiedOnly { get; set; }
    public DateOnly? AvailableOn { get; set; }
    public VerificationStatus? Verification { get; set; }
}
