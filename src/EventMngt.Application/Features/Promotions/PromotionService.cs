using EventMngt.Application.Common.Exceptions;
using EventMngt.Application.Common.Extensions;
using EventMngt.Application.Common.Interfaces;
using EventMngt.Application.Common.Models;
using EventMngt.Application.Features.Common;
using EventMngt.Domain.Common;
using EventMngt.Domain.Entities.Promotions;
using EventMngt.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace EventMngt.Application.Features.Promotions;

public sealed record OfferDto(Guid Id, string Title, string? Description, Guid? VendorId, string? VendorName, Guid? ListingId, int DiscountPercent, string? Code,
    string? ImageUrl, DateTime StartsAtUtc, DateTime EndsAtUtc, bool IsSeasonal, bool IsLive);
public sealed record SaveOfferRequest(string Title, string? Description, Guid? VendorId, Guid? ListingId, int DiscountPercent, string? Code, string? ImageUrl,
    DateTime StartsAtUtc, DateTime EndsAtUtc, bool IsSeasonal);

/// <summary>IsSponsored is always true: the frontend must label ads as sponsored.</summary>
public sealed record AdDto(Guid Id, string Title, string? Subtitle, string? ImageUrl, AdPlacement Placement, Guid? VendorId, string? VendorName, string? Link,
    string? CallToAction, DateTime StartsAtUtc, DateTime EndsAtUtc, AdStatus Status, int Impressions, int Clicks, bool IsSponsored);
public sealed record SaveAdRequest(string Title, string? Subtitle, string? ImageUrl, AdPlacement Placement, Guid? VendorId, string? Link, string? CallToAction,
    DateTime StartsAtUtc, DateTime EndsAtUtc);
public sealed record SetAdStatusRequest(AdStatus Status, string? Note);

public sealed class AdQuery : PageQuery
{
    public AdPlacement? Placement { get; set; }
    public AdStatus? Status { get; set; }
}

public sealed class SaveOfferRequestValidator : AbstractValidator<SaveOfferRequest>
{
    public SaveOfferRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.DiscountPercent).InclusiveBetween(1, 90);
        RuleFor(x => x.Code).MaximumLength(30).Matches("^[A-Z0-9-]+$").When(x => !string.IsNullOrEmpty(x.Code)).WithMessage("Use capital letters, numbers and dashes.");
        RuleFor(x => x.ImageUrl).MaximumLength(1000);
        RuleFor(x => x.EndsAtUtc).GreaterThan(x => x.StartsAtUtc).WithMessage("The offer must end after it starts.");
    }
}

public sealed class SaveAdRequestValidator : AbstractValidator<SaveAdRequest>
{
    public SaveAdRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Subtitle).MaximumLength(200);
        RuleFor(x => x.ImageUrl).MaximumLength(1000);
        RuleFor(x => x.Placement).IsInEnum();
        RuleFor(x => x.Link).MaximumLength(500);
        RuleFor(x => x.CallToAction).MaximumLength(40);
        RuleFor(x => x.EndsAtUtc).GreaterThan(x => x.StartsAtUtc).WithMessage("The ad must end after it starts.");
    }
}

public sealed class SetAdStatusRequestValidator : AbstractValidator<SetAdStatusRequest>
{
    public SetAdStatusRequestValidator()
    {
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.Note).NotEmpty().When(x => x.Status == AdStatus.Rejected).MaximumLength(500);
    }
}

public interface IPromotionService
{
    Task<IReadOnlyList<OfferDto>> LiveOffersAsync(Guid? vendorId, CancellationToken ct);
    Task<PagedResult<OfferDto>> AllOffersAsync(PageQuery query, CancellationToken ct);
    Task<OfferDto> CreateOfferAsync(SaveOfferRequest request, CancellationToken ct);
    Task<OfferDto> UpdateOfferAsync(Guid id, SaveOfferRequest request, CancellationToken ct);
    Task DeleteOfferAsync(Guid id, string? reason, CancellationToken ct);

    Task<IReadOnlyList<AdDto>> LiveAdsAsync(AdPlacement placement, CancellationToken ct);
    Task<PagedResult<AdDto>> AllAdsAsync(AdQuery query, CancellationToken ct);
    Task<IReadOnlyList<AdDto>> MyAdsAsync(CancellationToken ct);
    Task<AdDto> CreateAdAsync(SaveAdRequest request, CancellationToken ct);
    Task<AdDto> UpdateAdAsync(Guid id, SaveAdRequest request, CancellationToken ct);
    Task<AdDto> SetAdStatusAsync(Guid id, SetAdStatusRequest request, CancellationToken ct);
    Task TrackAsync(Guid id, bool click, CancellationToken ct);
    Task DeleteAdAsync(Guid id, string? reason, CancellationToken ct);
}

public sealed class PromotionService(IAppDbContext db, ICurrentUser currentUser, TimeProvider clock)
    : ServiceBase(db, currentUser, clock), IPromotionService
{
    private static readonly System.Linq.Expressions.Expression<Func<Offer, OfferDto>> OfferDto = o => new OfferDto(
        o.Id, o.Title, o.Description, o.VendorId, o.Vendor != null ? o.Vendor.Name : null, o.ListingId, o.DiscountPercent, o.Code, o.ImageUrl, o.StartsAtUtc, o.EndsAtUtc, o.IsSeasonal, false);

    private static readonly System.Linq.Expressions.Expression<Func<Advertisement, AdDto>> AdDto = a => new AdDto(
        a.Id, a.Title, a.Subtitle, a.ImageUrl, a.Placement, a.VendorId, a.Vendor != null ? a.Vendor.Name : null, a.Link, a.CallToAction, a.StartsAtUtc, a.EndsAtUtc,
        a.Status, a.Impressions, a.Clicks, true);

    public async Task<IReadOnlyList<OfferDto>> LiveOffersAsync(Guid? vendorId, CancellationToken ct)
    {
        var now = UtcNow;
        var list = await Db.Offers.AsNoTracking().Where(o => o.StartsAtUtc <= now && o.EndsAtUtc > now && (vendorId == null || o.VendorId == vendorId))
            .OrderBy(o => o.EndsAtUtc).Select(OfferDto).ToListAsync(ct);
        return list.Select(o => o with { IsLive = true }).ToList();
    }

    public async Task<PagedResult<OfferDto>> AllOffersAsync(PageQuery q, CancellationToken ct)
    {
        var now = UtcNow;
        var page = await Db.Offers.AsNoTracking().WithInactive(q.IncludeInactive).OrderByDescending(o => o.StartsAtUtc).Select(OfferDto).ToPagedAsync(q, ct);
        return page with { Items = page.Items.Select(o => o with { IsLive = o.StartsAtUtc <= now && o.EndsAtUtc > now }).ToList() };
    }

    public async Task<OfferDto> CreateOfferAsync(SaveOfferRequest r, CancellationToken ct)
    {
        var o = new Offer();
        await ApplyAsync(o, r, ct);
        Db.Offers.Add(o);
        await Db.SaveChangesAsync(ct);
        return await Db.Offers.AsNoTracking().Where(x => x.Id == o.Id).Select(OfferDto).FirstAsync(ct);
    }

    public async Task<OfferDto> UpdateOfferAsync(Guid id, SaveOfferRequest r, CancellationToken ct)
    {
        var o = await Db.Offers.GetOrThrowAsync(id, ct);
        await ApplyAsync(o, r, ct);
        await Db.SaveChangesAsync(ct);
        return await Db.Offers.AsNoTracking().Where(x => x.Id == id).Select(OfferDto).FirstAsync(ct);
    }

    public Task DeleteOfferAsync(Guid id, string? reason, CancellationToken ct) => SoftDeleteAsync<Offer>(id, reason, null, ct);

    public async Task<IReadOnlyList<AdDto>> LiveAdsAsync(AdPlacement placement, CancellationToken ct)
    {
        var now = UtcNow;
        return await Db.Advertisements.AsNoTracking().Where(a => a.Placement == placement && a.Status == AdStatus.Active && a.StartsAtUtc <= now && a.EndsAtUtc > now)
            .OrderBy(a => a.Impressions).Select(AdDto).Take(10).ToListAsync(ct);
    }

    public Task<PagedResult<AdDto>> AllAdsAsync(AdQuery q, CancellationToken ct)
    {
        var query = Db.Advertisements.AsNoTracking().WithInactive(q.IncludeInactive);
        if (q.Placement is { } p) query = query.Where(a => a.Placement == p);
        if (q.Status is { } s) query = query.Where(a => a.Status == s);
        return query.OrderByDescending(a => a.CreatedAtUtc).Select(AdDto).ToPagedAsync(q, ct);
    }

    public async Task<IReadOnlyList<AdDto>> MyAdsAsync(CancellationToken ct)
    {
        var vendorId = await MyVendorIdAsync(ct) ?? throw new NotFoundException("Vendor profile", "me");
        return await Db.Advertisements.AsNoTracking().Where(a => a.VendorId == vendorId).OrderByDescending(a => a.CreatedAtUtc).Select(AdDto).ToListAsync(ct);
    }

    public async Task<AdDto> CreateAdAsync(SaveAdRequest r, CancellationToken ct)
    {
        var ad = new Advertisement();
        await ApplyAsync(ad, r, ct);
        // Vendor-submitted ads wait for admin approval; admin-created ads can go live straight away.
        ad.Status = CurrentUser.IsAdmin ? AdStatus.Active : AdStatus.Pending;
        Db.Advertisements.Add(ad);
        await Db.SaveChangesAsync(ct);
        return await Db.Advertisements.AsNoTracking().Where(x => x.Id == ad.Id).Select(AdDto).FirstAsync(ct);
    }

    public async Task<AdDto> UpdateAdAsync(Guid id, SaveAdRequest r, CancellationToken ct)
    {
        var ad = await Db.Advertisements.GetOrThrowAsync(id, ct);
        var myVendor = await MyVendorIdAsync(ct);
        EnsureAdminOr(ad.VendorId != null && ad.VendorId == myVendor);
        await ApplyAsync(ad, r, ct);
        if (!CurrentUser.IsAdmin) ad.Status = AdStatus.Pending; // edits are re-checked
        await Db.SaveChangesAsync(ct);
        return await Db.Advertisements.AsNoTracking().Where(x => x.Id == id).Select(AdDto).FirstAsync(ct);
    }

    public async Task<AdDto> SetAdStatusAsync(Guid id, SetAdStatusRequest r, CancellationToken ct)
    {
        var ad = await Db.Advertisements.GetOrThrowAsync(id, ct);
        ad.Status = r.Status;
        await Db.SaveChangesAsync(ct);
        return await Db.Advertisements.AsNoTracking().Where(x => x.Id == id).Select(AdDto).FirstAsync(ct);
    }

    public async Task TrackAsync(Guid id, bool click, CancellationToken ct)
    {
        var rows = click
            ? await Db.Advertisements.Where(a => a.Id == id && a.Status == AdStatus.Active).ExecuteUpdateAsync(s => s.SetProperty(a => a.Clicks, a => a.Clicks + 1), ct)
            : await Db.Advertisements.Where(a => a.Id == id && a.Status == AdStatus.Active).ExecuteUpdateAsync(s => s.SetProperty(a => a.Impressions, a => a.Impressions + 1), ct);
        if (rows == 0) throw new NotFoundException("Advertisement", id);
    }

    public async Task DeleteAdAsync(Guid id, string? reason, CancellationToken ct)
    {
        var myVendor = await MyVendorIdAsync(ct);
        await SoftDeleteAsync<Advertisement>(id, reason, a => Require(a.VendorId != null && a.VendorId == myVendor), ct);
    }

    private async Task ApplyAsync(Offer o, SaveOfferRequest r, CancellationToken ct)
    {
        if (r.VendorId is { } vid && !await Db.Vendors.AnyAsync(v => v.Id == vid, ct)) throw RequestValidationException.For(nameof(r.VendorId), "Vendor not found.");
        if (r.ListingId is { } lid && !await Db.Listings.AnyAsync(l => l.Id == lid && (r.VendorId == null || l.VendorId == r.VendorId), ct))
            throw RequestValidationException.For(nameof(r.ListingId), "Listing not found for this vendor.");
        (o.Title, o.Description, o.VendorId, o.ListingId, o.DiscountPercent, o.Code, o.ImageUrl, o.StartsAtUtc, o.EndsAtUtc, o.IsSeasonal) =
            (r.Title.Trim(), r.Description, r.VendorId, r.ListingId, r.DiscountPercent, r.Code, r.ImageUrl, r.StartsAtUtc, r.EndsAtUtc, r.IsSeasonal);
    }

    private async Task ApplyAsync(Advertisement a, SaveAdRequest r, CancellationToken ct)
    {
        var vendorId = r.VendorId;
        if (!CurrentUser.IsAdmin)
        {
            vendorId = await MyVendorIdAsync(ct) ?? throw new BusinessRuleException("Create your business profile before advertising.");
            if (await Db.Vendors.AnyAsync(v => v.Id == vendorId && v.Status != AccountStatus.Active, ct))
                throw new BusinessRuleException("Your business profile isn’t active yet, so it can’t advertise.");
        }
        else if (vendorId is { } vid && !await Db.Vendors.AnyAsync(v => v.Id == vid, ct)) throw RequestValidationException.For(nameof(r.VendorId), "Vendor not found.");
        (a.Title, a.Subtitle, a.ImageUrl, a.Placement, a.VendorId, a.Link, a.CallToAction, a.StartsAtUtc, a.EndsAtUtc) =
            (r.Title.Trim(), r.Subtitle, r.ImageUrl, r.Placement, vendorId, r.Link, r.CallToAction, r.StartsAtUtc, r.EndsAtUtc);
    }
}
