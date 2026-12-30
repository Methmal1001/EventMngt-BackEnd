using EventMngt.Application.Common.Exceptions;
using EventMngt.Application.Common.Extensions;
using EventMngt.Application.Common.Interfaces;
using EventMngt.Application.Common.Models;
using EventMngt.Application.Features.Billing;
using EventMngt.Application.Features.Common;
using EventMngt.Application.Features.Gamification;
using EventMngt.Application.Features.Notifications;
using EventMngt.Application.Features.Vendors;
using EventMngt.Domain.Common;
using EventMngt.Domain.Entities.Listings;
using EventMngt.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EventMngt.Application.Features.Listings;

public interface IListingService
{
    Task<PagedResult<ListingDto>> SearchAsync(ListingQuery query, CancellationToken ct);
    Task<ListingDto> GetAsync(string idOrSlug, CancellationToken ct);
    Task<PagedResult<ListingDto>> MineAsync(ListingQuery query, CancellationToken ct);
    Task<ListingDto> CreateAsync(SaveListingRequest request, CancellationToken ct);
    Task<ListingDto> UpdateAsync(Guid id, SaveListingRequest request, CancellationToken ct);
    Task<ListingDto> SubmitAsync(Guid id, CancellationToken ct);
    Task<ListingDto> WithdrawAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<ModerationEntryDto>> HistoryAsync(Guid id, CancellationToken ct);
    Task<PagedResult<ListingDto>> ModerationQueueAsync(ListingQuery query, CancellationToken ct);
    Task<ListingDto> ModerateAsync(Guid id, ModerateListingRequest request, CancellationToken ct);
    Task DeleteAsync(Guid id, string? reason, CancellationToken ct);
    Task RestoreListingAsync(Guid id, CancellationToken ct);
}

public sealed class ListingService(IAppDbContext db, ICurrentUser currentUser, TimeProvider clock, INotificationService notifications, IGamificationService gamification)
    : ServiceBase(db, currentUser, clock), IListingService
{
    private static readonly System.Linq.Expressions.Expression<Func<Listing, ListingDto>> ToDto = l => new ListingDto(
        l.Id, l.Slug, l.Title, l.VendorId, l.Vendor.Name, l.Vendor.Slug, new NamedRef(l.ServiceType.Id, l.ServiceType.Slug, l.ServiceType.Name),
        l.Categories.Select(c => c.CategoryId).ToList(), l.Description, l.ImageUrl, l.Gallery,
        l.Packages.OrderBy(p => p.Tier).Select(p => new PackageDto(p.Id, p.Tier, p.Name, p.Price, p.Description, p.Features)).ToList(),
        l.Packages.Min(p => (decimal?)p.Price), l.DiscountPercent, l.OfferEndsAtUtc, l.Status, l.ModerationNote, l.SubmittedAtUtc, l.ReviewedAtUtc,
        l.Views, l.BookingCount, l.CreatedAtUtc);

    public Task<PagedResult<ListingDto>> SearchAsync(ListingQuery q, CancellationToken ct)
    {
        var query = Filter(Db.Listings.AsNoTracking().Where(l => l.Status == ListingStatus.Published && l.Vendor.Status == AccountStatus.Active), q);
        return Sort(query, q).Select(ToDto).ToPagedAsync(q, ct);
    }

    public async Task<ListingDto> GetAsync(string idOrSlug, CancellationToken ct)
    {
        var isId = Guid.TryParse(idOrSlug, out var id);
        var myVendor = await MyVendorIdAsync(ct);
        // Unpublished listings are visible only to their vendor and admins.
        var dto = await Db.Listings.AsNoTracking().Where(l => isId ? l.Id == id : l.Slug == idOrSlug)
            .Where(l => l.Status == ListingStatus.Published || l.VendorId == myVendor || CurrentUser.IsAdmin)
            .Select(ToDto).FirstOrDefaultAsync(ct) ?? throw new NotFoundException("Listing", idOrSlug);
        if (dto.Status == ListingStatus.Published && dto.VendorId != myVendor)
            await Db.Listings.Where(l => l.Id == dto.Id).ExecuteUpdateAsync(s => s.SetProperty(l => l.Views, l => l.Views + 1), ct);
        return dto;
    }

    public async Task<PagedResult<ListingDto>> MineAsync(ListingQuery q, CancellationToken ct)
    {
        var vendorId = await MyVendorIdAsync(ct) ?? throw new NotFoundException("Vendor profile", "me");
        var query = Filter(Db.Listings.AsNoTracking().Where(l => l.VendorId == vendorId), q);
        return await Sort(query, q).Select(ToDto).ToPagedAsync(q, ct);
    }

    public async Task<ListingDto> CreateAsync(SaveListingRequest r, CancellationToken ct)
    {
        var vendorId = await MyVendorIdAsync(ct) ?? throw new BusinessRuleException("Create your business profile before adding listings.");
        await EnsureRoomForNewListingAsync(vendorId, ct);
        var listing = new Listing { VendorId = vendorId };
        await ApplyAsync(listing, r, ct);
        listing.Slug = await UniqueSlugAsync(Slug.From(r.Title), ct);
        Db.Listings.Add(listing);
        await Db.SaveChangesAsync(ct);
        return await GetOwnedDtoAsync(listing.Id, ct);
    }

    public async Task<ListingDto> UpdateAsync(Guid id, SaveListingRequest r, CancellationToken ct)
    {
        var listing = await OwnedAsync(id, ct);
        await ApplyAsync(listing, r, ct);
        // Editing a live listing sends it back for review, so unreviewed content never goes public.
        if (listing.Status == ListingStatus.Published)
        {
            listing.Status = ListingStatus.PendingReview;
            listing.SubmittedAtUtc = UtcNow;
            Log(listing, ModerationAction.Resubmitted, "Edited after publishing");
        }
        await Db.SaveChangesAsync(ct);
        return await GetOwnedDtoAsync(id, ct);
    }

    public async Task<ListingDto> SubmitAsync(Guid id, CancellationToken ct)
    {
        var listing = await OwnedAsync(id, ct);
        var vendorStatus = await Db.Vendors.Where(v => v.Id == listing.VendorId).Select(v => v.Status).FirstAsync(ct);
        if (!CurrentUser.IsAdmin && vendorStatus != AccountStatus.Active)
            throw new BusinessRuleException(vendorStatus == AccountStatus.PendingPayment
                ? "Your plan payment is waiting for approval. The listing is saved as a draft and goes to review as soon as the payment is approved."
                : "Your business profile isn’t active, so listings can’t be sent for review.");
        if (!CurrentUser.IsAdmin && listing.Status is not ListingStatus.PendingReview)
        {
            var plan = await Db.Vendors.Where(v => v.Id == listing.VendorId).Select(v => v.Membership).FirstAsync(ct);
            var limit = MembershipPricing.ListingLimit(plan);
            var live = await Db.Listings.CountAsync(l => l.VendorId == listing.VendorId && l.Id != id && (l.Status == ListingStatus.Published || l.Status == ListingStatus.PendingReview), ct);
            if (live >= limit) throw new BusinessRuleException($"Your {plan} plan allows {limit} live or in-review listing{(limit == 1 ? "" : "s")}. Unpublish another listing or upgrade your plan.");
        }
        var resubmit = listing.Status is ListingStatus.ChangesRequested or ListingStatus.Rejected;
        listing.Submit(UtcNow);
        Log(listing, resubmit ? ModerationAction.Resubmitted : ModerationAction.Submitted, null);
        await Db.SaveChangesAsync(ct);
        return await GetOwnedDtoAsync(id, ct);
    }

    public async Task<ListingDto> WithdrawAsync(Guid id, CancellationToken ct)
    {
        var listing = await OwnedAsync(id, ct);
        if (listing.Status is not (ListingStatus.PendingReview or ListingStatus.Published)) throw new BusinessRuleException("Only listings under review or live can be withdrawn.");
        listing.Status = ListingStatus.Draft;
        Log(listing, ModerationAction.Withdrawn, null);
        await Db.SaveChangesAsync(ct);
        return await GetOwnedDtoAsync(id, ct);
    }

    public async Task<IReadOnlyList<ModerationEntryDto>> HistoryAsync(Guid id, CancellationToken ct)
    {
        await OwnedAsync(id, ct);
        return await Db.ListingModerationLogs.AsNoTracking().Where(m => m.ListingId == id).OrderByDescending(m => m.CreatedAtUtc)
            .Select(m => new ModerationEntryDto(m.Action, m.Note, m.ActorName, m.CreatedAtUtc)).ToListAsync(ct);
    }

    public Task<PagedResult<ListingDto>> ModerationQueueAsync(ListingQuery q, CancellationToken ct)
    {
        var query = Filter(Db.Listings.AsNoTracking().WithInactive(q.IncludeInactive), q);
        if (q.Status is null) query = query.Where(l => l.Status == ListingStatus.PendingReview);
        return query.OrderBy(l => l.SubmittedAtUtc).Select(ToDto).ToPagedAsync(q, ct);
    }

    public async Task<ListingDto> ModerateAsync(Guid id, ModerateListingRequest r, CancellationToken ct)
    {
        var listing = await Db.Listings.Include(l => l.Vendor).GetOrThrowAsync(id, ct);
        listing.Review(r.Decision, r.Note, UtcNow);
        if (r.AdminNotes is not null) listing.AdminNotes = r.AdminNotes;
        Log(listing, r.Decision, r.Note);

        var (title, body) = r.Decision switch
        {
            ModerationAction.Approved => ("Listing approved", $"“{listing.Title}” is now live."),
            ModerationAction.ChangesRequested => ("Changes requested", $"“{listing.Title}”: {r.Note}"),
            ModerationAction.Rejected => ("Listing not approved", $"“{listing.Title}”: {r.Note}"),
            _ => ("Listing unpublished", $"“{listing.Title}” was taken offline. {r.Note}"),
        };
        notifications.Notify(listing.Vendor.OwnerUserId, NotificationType.System, title, body, $"/vendor/listings/{listing.Id}");
        if (r.Decision == ModerationAction.Approved) await gamification.AwardAsync(listing.Vendor.OwnerUserId, "listing_updated", listing.Id.ToString(), ct);
        await Db.SaveChangesAsync(ct);
        return await Db.Listings.AsNoTracking().Where(l => l.Id == id).Select(ToDto).FirstAsync(ct);
    }

    public async Task DeleteAsync(Guid id, string? reason, CancellationToken ct)
    {
        var myVendor = await MyVendorIdAsync(ct);
        await SoftDeleteAsync<Listing>(id, reason, l => Require(l.VendorId == myVendor), ct);
    }

    public Task RestoreListingAsync(Guid id, CancellationToken ct) => RestoreAsync<Listing>(id, ct);

    // ---------- helpers ----------

    private static IQueryable<Listing> Filter(IQueryable<Listing> query, ListingQuery q)
    {
        if (q.VendorId is { } vid) query = query.Where(l => l.VendorId == vid);
        if (q.Status is { } status) query = query.Where(l => l.Status == status);
        if (!string.IsNullOrWhiteSpace(q.Search)) query = query.Where(l => l.Title.Contains(q.Search) || l.Vendor.Name.Contains(q.Search));
        if (!string.IsNullOrWhiteSpace(q.Service))
            query = Guid.TryParse(q.Service, out var sid) ? query.Where(l => l.ServiceTypeId == sid) : query.Where(l => l.ServiceType.Slug == q.Service);
        if (!string.IsNullOrWhiteSpace(q.Category))
            query = Guid.TryParse(q.Category, out var cid) ? query.Where(l => l.Categories.Any(c => c.CategoryId == cid)) : query.Where(l => l.Categories.Any(c => c.Category.Slug == q.Category));
        return query;
    }

    private static IQueryable<Listing> Sort(IQueryable<Listing> query, ListingQuery q) => (q.SortBy?.ToLowerInvariant()) switch
    {
        "price" => q.Descending ? query.OrderByDescending(l => l.Packages.Min(p => p.Price)) : query.OrderBy(l => l.Packages.Min(p => p.Price)),
        "newest" => query.OrderByDescending(l => l.CreatedAtUtc),
        "popular" => query.OrderByDescending(l => l.BookingCount).ThenByDescending(l => l.Views),
        _ => query.OrderByKey(l => l.Title, q.Descending),
    };

    private async Task<Listing> OwnedAsync(Guid id, CancellationToken ct)
    {
        var listing = await Db.Listings.Include(l => l.Packages).Include(l => l.Categories).GetOrThrowAsync(id, ct);
        var myVendor = await MyVendorIdAsync(ct);
        if (listing.VendorId != myVendor && !CurrentUser.IsAdmin) throw new ForbiddenException();
        return listing;
    }

    /// <summary>
    /// A plan holds at most its listing limit, drafts included (only rejected listings don't count),
    /// so every listing a vendor has can go live. Same rule as the Vendor Studio "New listing" button.
    /// </summary>
    private async Task EnsureRoomForNewListingAsync(Guid vendorId, CancellationToken ct)
    {
        if (CurrentUser.IsAdmin) return;
        var plan = await Db.Vendors.Where(v => v.Id == vendorId).Select(v => v.Membership).FirstAsync(ct);
        var limit = MembershipPricing.ListingLimit(plan);
        var held = await Db.Listings.CountAsync(l => l.VendorId == vendorId && l.Status != ListingStatus.Rejected, ct);
        if (held >= limit)
            throw new BusinessRuleException($"Your {plan} plan includes {limit} listing{(limit == 1 ? "" : "s")}, and all are in use. Upgrade your plan or delete a listing to add a new one.");
    }

    private Task<ListingDto> GetOwnedDtoAsync(Guid id, CancellationToken ct) => Db.Listings.AsNoTracking().Where(l => l.Id == id).Select(ToDto).FirstAsync(ct);

    private async Task ApplyAsync(Listing l, SaveListingRequest r, CancellationToken ct)
    {
        if (!await Db.ServiceTypes.AnyAsync(s => s.Id == r.ServiceTypeId, ct)) throw RequestValidationException.For(nameof(r.ServiceTypeId), "Choose a valid service type.");
        var wanted = r.CategoryIds.Distinct().ToHashSet();
        if (await Db.EventCategories.CountAsync(c => wanted.Contains(c.Id), ct) != wanted.Count) throw RequestValidationException.For(nameof(r.CategoryIds), "One or more event types do not exist.");

        l.Title = r.Title.Trim();
        l.ServiceTypeId = r.ServiceTypeId;
        l.Description = r.Description?.Trim();
        l.ImageUrl = r.ImageUrl;
        l.Gallery = r.Gallery ?? [];
        l.DiscountPercent = r.DiscountPercent;
        l.OfferEndsAtUtc = r.DiscountPercent.HasValue ? r.OfferEndsAtUtc : null;

        foreach (var old in l.Categories.Where(c => !wanted.Contains(c.CategoryId)).ToList()) { old.Deactivate(CurrentUser.UserId, "Category removed", UtcNow); }
        foreach (var cid in wanted.Where(cid => l.Categories.All(c => c.CategoryId != cid))) l.Categories.Add(new ListingCategory { ListingId = l.Id, CategoryId = cid });

        // Packages are matched by tier; removed tiers are deactivated, never physically deleted.
        foreach (var old in l.Packages.Where(p => r.Packages.All(x => x.Tier != p.Tier)).ToList()) { old.Deactivate(CurrentUser.UserId, "Removed from listing", UtcNow); }
        foreach (var p in r.Packages)
        {
            var pkg = l.Packages.FirstOrDefault(x => x.Tier == p.Tier);
            if (pkg is null) { pkg = new ListingPackage { ListingId = l.Id, Tier = p.Tier }; l.Packages.Add(pkg); }
            (pkg.Name, pkg.Price, pkg.Description) = (p.Name.Trim(), p.Price, p.Description?.Trim());
            pkg.Features = p.Features?.Select(f => f.Trim()).Where(f => f.Length > 0).ToList() ?? [];
        }
    }

    private void Log(Listing l, ModerationAction action, string? note) =>
        Db.ListingModerationLogs.Add(new ListingModerationLog { ListingId = l.Id, Action = action, Note = note, ActorUserId = CurrentUser.UserId, ActorName = CurrentUser.IsAdmin ? "VELORA team" : "Vendor" });

    private async Task<string> UniqueSlugAsync(string slug, CancellationToken ct)
    {
        var candidate = slug;
        for (var i = 2; await Db.Listings.IgnoreQueryFilters().AnyAsync(l => l.Slug == candidate, ct); i++) candidate = $"{slug}-{i}";
        return candidate;
    }
}
