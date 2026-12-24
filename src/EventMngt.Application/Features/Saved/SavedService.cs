using EventMngt.Application.Common.Exceptions;
using EventMngt.Application.Common.Extensions;
using EventMngt.Application.Common.Interfaces;
using EventMngt.Application.Features.Common;
using EventMngt.Application.Features.Gamification;
using EventMngt.Domain.Common;
using EventMngt.Domain.Entities.Engagement;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace EventMngt.Application.Features.Saved;

public sealed record WishlistItemDto(Guid VendorId, string VendorName, string VendorSlug, string? LogoUrl, string? CoverUrl, string ServiceType, string District, DateTime SavedAtUtc);
public sealed record ComparisonDto(Guid Id, string Name, IReadOnlyList<Guid> VendorIds, DateTime CreatedAtUtc);
public sealed record SaveComparisonRequest(string Name, List<Guid> VendorIds);
public sealed record WishlistToggleResult(bool Saved);

public sealed class SaveComparisonRequestValidator : AbstractValidator<SaveComparisonRequest>
{
    public SaveComparisonRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(60);
        RuleFor(x => x.VendorIds).NotNull().Must(v => v.Distinct().Count() is >= 2 and <= SavedService.CompareLimit)
            .WithMessage($"Compare between 2 and {SavedService.CompareLimit} vendors.");
    }
}

public interface ISavedService
{
    Task<IReadOnlyList<WishlistItemDto>> WishlistAsync(CancellationToken ct);
    Task<WishlistToggleResult> AddToWishlistAsync(Guid vendorId, CancellationToken ct);
    Task RemoveFromWishlistAsync(Guid vendorId, CancellationToken ct);
    Task<IReadOnlyList<ComparisonDto>> ComparisonsAsync(CancellationToken ct);
    Task<ComparisonDto> SaveComparisonAsync(SaveComparisonRequest request, CancellationToken ct);
    Task DeleteComparisonAsync(Guid id, string? reason, CancellationToken ct);
}

public sealed class SavedService(IAppDbContext db, ICurrentUser currentUser, TimeProvider clock, IGamificationService gamification)
    : ServiceBase(db, currentUser, clock), ISavedService
{
    public const int CompareLimit = 4;

    public async Task<IReadOnlyList<WishlistItemDto>> WishlistAsync(CancellationToken ct)
    {
        var me = CurrentUser.RequireUserId();
        return await Db.WishlistItems.AsNoTracking().Where(w => w.UserId == me).OrderByDescending(w => w.CreatedAtUtc)
            .Select(w => new WishlistItemDto(w.VendorId, w.Vendor.Name, w.Vendor.Slug, w.Vendor.LogoUrl, w.Vendor.CoverUrl, w.Vendor.ServiceType.Name, w.Vendor.District, w.CreatedAtUtc))
            .ToListAsync(ct);
    }

    public async Task<WishlistToggleResult> AddToWishlistAsync(Guid vendorId, CancellationToken ct)
    {
        var me = CurrentUser.RequireUserId();
        if (!await Db.Vendors.AnyAsync(v => v.Id == vendorId, ct)) throw new NotFoundException("Vendor", vendorId);
        if (await Db.WishlistItems.AnyAsync(w => w.UserId == me && w.VendorId == vendorId, ct)) return new WishlistToggleResult(true);
        Db.WishlistItems.Add(new WishlistItem { UserId = me, VendorId = vendorId });
        await gamification.AwardAsync(me, "vendor_saved", vendorId.ToString(), ct);
        await Db.SaveChangesAsync(ct);
        return new WishlistToggleResult(true);
    }

    public async Task RemoveFromWishlistAsync(Guid vendorId, CancellationToken ct)
    {
        var me = CurrentUser.RequireUserId();
        var item = await Db.WishlistItems.FirstOrDefaultAsync(w => w.UserId == me && w.VendorId == vendorId, ct);
        if (item is null) return;
        item.Deactivate(me, "Removed from wishlist", UtcNow);
        await Db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<ComparisonDto>> ComparisonsAsync(CancellationToken ct)
    {
        var me = CurrentUser.RequireUserId();
        return await Db.SavedComparisons.AsNoTracking().Where(c => c.UserId == me).OrderByDescending(c => c.CreatedAtUtc)
            .Select(c => new ComparisonDto(c.Id, c.Name, c.Vendors.OrderBy(v => v.SortOrder).Select(v => v.VendorId).ToList(), c.CreatedAtUtc)).ToListAsync(ct);
    }

    public async Task<ComparisonDto> SaveComparisonAsync(SaveComparisonRequest r, CancellationToken ct)
    {
        var me = CurrentUser.RequireUserId();
        var ids = r.VendorIds.Distinct().ToList();
        if (await Db.Vendors.CountAsync(v => ids.Contains(v.Id), ct) != ids.Count) throw RequestValidationException.For(nameof(r.VendorIds), "One or more vendors do not exist.");
        var comparison = new SavedComparison { UserId = me, Name = r.Name.Trim() };
        for (var i = 0; i < ids.Count; i++) comparison.Vendors.Add(new SavedComparisonVendor { SavedComparisonId = comparison.Id, VendorId = ids[i], SortOrder = i });
        Db.SavedComparisons.Add(comparison);
        await gamification.AwardAsync(me, "vendors_compared", string.Join('+', ids.OrderBy(x => x)), ct);
        await Db.SaveChangesAsync(ct);
        return new ComparisonDto(comparison.Id, comparison.Name, ids, comparison.CreatedAtUtc);
    }

    public Task DeleteComparisonAsync(Guid id, string? reason, CancellationToken ct)
    {
        var me = CurrentUser.UserId;
        return SoftDeleteAsync<SavedComparison>(id, reason, c => Require(c.UserId == me), ct);
    }
}
