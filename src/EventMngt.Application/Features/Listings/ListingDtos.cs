using EventMngt.Application.Common.Models;
using EventMngt.Application.Features.Vendors;
using EventMngt.Domain.Enums;

namespace EventMngt.Application.Features.Listings;

public sealed record PackageDto(Guid Id, PackageTier Tier, string Name, decimal Price, string? Description, IReadOnlyList<string> Features);
public sealed record ModerationEntryDto(ModerationAction Action, string? Note, string ActorName, DateTime CreatedAtUtc);

public sealed record ListingDto(
    Guid Id, string Slug, string Title, Guid VendorId, string VendorName, string VendorSlug, NamedRef ServiceType, IReadOnlyList<Guid> CategoryIds,
    string? Description, string? ImageUrl, IReadOnlyList<string> Gallery, IReadOnlyList<PackageDto> Packages, decimal? StartingPrice,
    int? DiscountPercent, DateTime? OfferEndsAtUtc, ListingStatus Status, string? ModerationNote, DateTime? SubmittedAtUtc, DateTime? ReviewedAtUtc,
    int Views, int BookingCount, DateTime CreatedAtUtc);

public sealed record SavePackageRequest(PackageTier Tier, string Name, decimal Price, string? Description, List<string>? Features);
public sealed record SaveListingRequest(string Title, Guid ServiceTypeId, List<Guid> CategoryIds, string? Description, string? ImageUrl,
    List<string>? Gallery, List<SavePackageRequest> Packages, int? DiscountPercent, DateTime? OfferEndsAtUtc);
public sealed record ModerateListingRequest(ModerationAction Decision, string? Note, string? AdminNotes);

public sealed class ListingQuery : PageQuery
{
    public Guid? VendorId { get; set; }
    public string? Service { get; set; }
    public string? Category { get; set; }
    public ListingStatus? Status { get; set; }
}
