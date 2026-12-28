using EventMngt.Application.Common.Exceptions;
using EventMngt.Application.Common.Extensions;
using EventMngt.Application.Common.Interfaces;
using EventMngt.Application.Common.Models;
using EventMngt.Application.Features.Common;
using EventMngt.Application.Features.Notifications;
using EventMngt.Domain.Common;
using EventMngt.Domain.Entities.Vendors;
using EventMngt.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EventMngt.Application.Features.Vendors;

public interface IVendorService
{
    Task<PagedResult<VendorSummaryDto>> SearchAsync(VendorQuery query, CancellationToken ct);
    Task<VendorDetailDto> GetAsync(string idOrSlug, CancellationToken ct);
    Task RecordViewAsync(Guid id, CancellationToken ct);

    Task<MyVendorDto> MineAsync(CancellationToken ct);
    /// <summary>awaitingPayment: a paid plan was chosen, so the profile stays hidden until the payment proof is approved.</summary>
    Task<MyVendorDto> CreateMineAsync(SaveVendorRequest request, bool awaitingPayment, CancellationToken ct);
    Task<MyVendorDto> UpdateMineAsync(SaveVendorRequest request, CancellationToken ct);
    Task<MyVendorDto> RequestVerificationAsync(CancellationToken ct);
    Task<VendorMediaDto> AddMediaAsync(AddMediaRequest request, CancellationToken ct);
    Task DeleteMediaAsync(Guid mediaId, string? reason, CancellationToken ct);
    Task<IReadOnlyList<VendorFaqDto>> SaveFaqsAsync(SaveVendorFaqsRequest request, CancellationToken ct);
    Task ReorderMediaAsync(ReorderMediaRequest request, CancellationToken ct);
    Task<IReadOnlyList<DateOnly>> SetUnavailableDatesAsync(SetUnavailableDatesRequest request, CancellationToken ct);

    Task<PagedResult<AdminVendorDto>> AdminListAsync(VendorQuery query, CancellationToken ct);
    Task DecideVerificationAsync(Guid id, VerificationDecisionRequest request, CancellationToken ct);
    Task SetFeaturedAsync(Guid id, SetFeaturedRequest request, CancellationToken ct);
    Task SetStatusAsync(Guid id, SetVendorStatusRequest request, CancellationToken ct);
    Task DeleteAsync(Guid id, string? reason, CancellationToken ct);
    Task RestoreVendorAsync(Guid id, CancellationToken ct);
}

public sealed class VendorService(IAppDbContext db, ICurrentUser currentUser, TimeProvider clock, INotificationService notifications)
    : ServiceBase(db, currentUser, clock), IVendorService
{
    public const int MaxVideos = 4;
    public const int MaxVideoSeconds = 60;
    public const int MaxImages = 40;

    private sealed class Row
    {
        public required Vendor V { get; init; }
        public double Rating { get; init; }
        public int Reviews { get; init; }
        public decimal? Price { get; init; }
        public int? Discount { get; init; }
    }

    private IQueryable<Row> Rows(IQueryable<Vendor> vendors) => vendors.Select(v => new Row
    {
        V = v,
        Rating = Db.Reviews.Where(r => r.VendorId == v.Id && r.Status == ReviewStatus.Published).Average(r => (double?)r.Rating) ?? 0,
        Reviews = Db.Reviews.Count(r => r.VendorId == v.Id && r.Status == ReviewStatus.Published),
        Price = Db.ListingPackages.Where(p => p.Listing.VendorId == v.Id && p.Listing.Status == ListingStatus.Published).Min(p => (decimal?)p.Price),
        Discount = Db.Listings.Where(l => l.VendorId == v.Id && l.Status == ListingStatus.Published).Max(l => l.DiscountPercent),
    });

    private static IQueryable<VendorSummaryDto> ToSummary(IQueryable<Row> rows) => rows.Select(x => new VendorSummaryDto(
        x.V.Id, x.V.Slug, x.V.Name, x.V.Tagline, x.V.LogoUrl, x.V.CoverUrl, new NamedRef(x.V.ServiceType.Id, x.V.ServiceType.Slug, x.V.ServiceType.Name), x.V.District,
        Math.Round(x.Rating, 1), x.Reviews, x.Price, x.Discount, x.V.Verification == VerificationStatus.Verified, x.V.YearsExperience,
        x.V.Specialities, x.V.Categories.Select(c => c.CategoryId).ToList(),
        x.V.IsFeatured, x.V.Membership, x.V.ProfileViews, x.V.ResponseHours, x.V.CreatedAtUtc));

    public Task<PagedResult<VendorSummaryDto>> SearchAsync(VendorQuery q, CancellationToken ct)
    {
        var vendors = Db.Vendors.AsNoTracking().Where(v => v.Status == AccountStatus.Active);
        if (!string.IsNullOrWhiteSpace(q.Search))
            vendors = vendors.Where(v => v.Name.Contains(q.Search) || (v.Tagline != null && v.Tagline.Contains(q.Search)) || v.ServiceType.Name.Contains(q.Search) || v.District.Contains(q.Search));
        if (!string.IsNullOrWhiteSpace(q.Service))
            vendors = Guid.TryParse(q.Service, out var sid) ? vendors.Where(v => v.ServiceTypeId == sid) : vendors.Where(v => v.ServiceType.Slug == q.Service);
        if (!string.IsNullOrWhiteSpace(q.Category))
            vendors = Guid.TryParse(q.Category, out var cid) ? vendors.Where(v => v.Categories.Any(c => c.CategoryId == cid)) : vendors.Where(v => v.Categories.Any(c => c.Category.Slug == q.Category));
        if (!string.IsNullOrWhiteSpace(q.District)) vendors = vendors.Where(v => v.District == q.District || v.ServiceAreas.Contains(q.District));
        if (!string.IsNullOrWhiteSpace(q.Speciality)) vendors = vendors.Where(v => v.Specialities.Contains(q.Speciality));
        if (q.VerifiedOnly) vendors = vendors.Where(v => v.Verification == VerificationStatus.Verified);
        if (q.AvailableOn is { } day) vendors = vendors.Where(v => !v.UnavailableDates.Any(d => d.Date == day));

        var rows = Rows(vendors);
        if (q.MinRating is { } min) rows = rows.Where(x => x.Rating >= min);
        if (q.MaxPrice is { } max) rows = rows.Where(x => x.Price != null && x.Price <= max);

        // Organic ranking: a Bayesian average of ratings plus a small verified bonus.
        // Membership plan and advertising are deliberately NOT part of this order.
        rows = (q.SortBy?.ToLowerInvariant()) switch
        {
            "rating" => rows.OrderByDescending(x => x.Rating).ThenByDescending(x => x.Reviews),
            "reviews" => rows.OrderByDescending(x => x.Reviews),
            "price" => q.Descending ? rows.OrderByDescending(x => x.Price) : rows.OrderBy(x => x.Price == null).ThenBy(x => x.Price),
            "newest" => rows.OrderByDescending(x => x.V.CreatedAtUtc),
            "name" => rows.OrderByKey(x => x.V.Name, q.Descending),
            _ => rows.OrderByDescending(x => (x.Rating * x.Reviews + 4.0 * 3) / (x.Reviews + 3) + (x.V.Verification == VerificationStatus.Verified ? 0.3 : 0)).ThenBy(x => x.V.Name),
        };
        return ToSummary(rows).ToPagedAsync(q, ct);
    }

    public async Task<VendorDetailDto> GetAsync(string idOrSlug, CancellationToken ct)
    {
        var isId = Guid.TryParse(idOrSlug, out var id);
        var vendor = await Db.Vendors.AsNoTracking().FirstOrDefaultAsync(v => (isId ? v.Id == id : v.Slug == idOrSlug) && v.Status == AccountStatus.Active, ct)
            ?? throw new NotFoundException("Vendor", idOrSlug);
        return await DetailAsync(vendor.Id, publishedOnly: true, ct);
    }

    public async Task RecordViewAsync(Guid id, CancellationToken ct)
    {
        var vendor = await Db.Vendors.GetOrThrowAsync(id, ct);
        if (vendor.OwnerUserId == CurrentUser.UserId) return; // owners don't inflate their own views
        vendor.ProfileViews++;
        await Db.SaveChangesAsync(ct);
    }

    public async Task<MyVendorDto> MineAsync(CancellationToken ct)
    {
        var id = await MyVendorIdAsync(ct) ?? throw new NotFoundException("Vendor profile", "me");
        return await MyDtoAsync(id, ct);
    }

    public async Task<MyVendorDto> CreateMineAsync(SaveVendorRequest r, bool awaitingPayment, CancellationToken ct)
    {
        if (await MyVendorIdAsync(ct) is not null) throw new ConflictException("You already have a business profile.");
        var vendor = new Vendor { OwnerUserId = CurrentUser.RequireUserId(), Status = awaitingPayment ? AccountStatus.PendingPayment : AccountStatus.Active };
        await ApplyAsync(vendor, r, ct);
        vendor.Slug = await UniqueSlugAsync(Slug.From(r.Name), null, ct);
        Db.Vendors.Add(vendor);
        await Db.SaveChangesAsync(ct);
        return await MyDtoAsync(vendor.Id, ct);
    }

    public async Task<MyVendorDto> UpdateMineAsync(SaveVendorRequest r, CancellationToken ct)
    {
        var id = await MyVendorIdAsync(ct) ?? throw new NotFoundException("Vendor profile", "me");
        var vendor = await Db.Vendors.Include(v => v.Categories).FirstAsync(v => v.Id == id, ct);
        await ApplyAsync(vendor, r, ct);
        await Db.SaveChangesAsync(ct);
        return await MyDtoAsync(id, ct);
    }

    public async Task<MyVendorDto> RequestVerificationAsync(CancellationToken ct)
    {
        var id = await MyVendorIdAsync(ct) ?? throw new NotFoundException("Vendor profile", "me");
        var vendor = await Db.Vendors.FirstAsync(v => v.Id == id, ct);
        if (vendor.Verification == VerificationStatus.Verified) throw new BusinessRuleException("Your business is already verified.");
        if (string.IsNullOrWhiteSpace(vendor.RegistrationNo)) throw RequestValidationException.For("registrationNo", "Add your business registration number first.");
        vendor.Verification = VerificationStatus.Pending;
        vendor.VerificationNote = null;
        await Db.SaveChangesAsync(ct);
        return await MyDtoAsync(id, ct);
    }

    public async Task<VendorMediaDto> AddMediaAsync(AddMediaRequest r, CancellationToken ct)
    {
        var id = await MyVendorIdAsync(ct) ?? throw new NotFoundException("Vendor profile", "me");
        var count = await Db.VendorMedia.CountAsync(m => m.VendorId == id && m.MediaType == r.MediaType, ct);
        if (r.MediaType == MediaType.Video && count >= MaxVideos) throw new BusinessRuleException($"You can add up to {MaxVideos} videos.");
        if (r.MediaType == MediaType.Image && count >= MaxImages) throw new BusinessRuleException($"You can add up to {MaxImages} photos.");
        var media = new VendorMedia { VendorId = id, MediaType = r.MediaType, Url = r.Url, ThumbnailUrl = r.ThumbnailUrl, Title = r.Title, DurationSeconds = r.DurationSeconds, SortOrder = count };
        Db.VendorMedia.Add(media);
        await Db.SaveChangesAsync(ct);
        return new VendorMediaDto(media.Id, media.MediaType, media.Url, media.ThumbnailUrl, media.Title, media.DurationSeconds, media.SortOrder);
    }

    public async Task DeleteMediaAsync(Guid mediaId, string? reason, CancellationToken ct)
    {
        var myId = await MyVendorIdAsync(ct);
        await SoftDeleteAsync<VendorMedia>(mediaId, reason, m => Require(m.VendorId == myId), ct);
    }

    /// <summary>Sets the display order of the vendor's photos and videos (ids in the wanted order; others keep their place after them).</summary>
    public async Task ReorderMediaAsync(ReorderMediaRequest r, CancellationToken ct)
    {
        var id = await MyVendorIdAsync(ct) ?? throw new NotFoundException("Vendor profile", "me");
        var media = await Db.VendorMedia.Where(m => m.VendorId == id).ToListAsync(ct);
        var order = r.MediaIds.Distinct().Select((mid, i) => (mid, i)).ToDictionary(x => x.mid, x => x.i);
        foreach (var m in media) m.SortOrder = order.TryGetValue(m.Id, out var i) ? i : order.Count + m.SortOrder;
        await Db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<VendorFaqDto>> SaveFaqsAsync(SaveVendorFaqsRequest r, CancellationToken ct)
    {
        var id = await MyVendorIdAsync(ct) ?? throw new NotFoundException("Vendor profile", "me");
        foreach (var old in await Db.VendorFaqs.Where(f => f.VendorId == id).ToListAsync(ct)) old.Deactivate(CurrentUser.UserId, "Replaced", UtcNow);
        var faqs = r.Faqs.Select((f, i) => new VendorFaq { VendorId = id, Question = f.Question.Trim(), Answer = f.Answer.Trim(), SortOrder = i }).ToList();
        Db.VendorFaqs.AddRange(faqs);
        await Db.SaveChangesAsync(ct);
        return faqs.Select(f => new VendorFaqDto(f.Id, f.Question, f.Answer, f.SortOrder)).ToList();
    }

    public async Task<IReadOnlyList<DateOnly>> SetUnavailableDatesAsync(SetUnavailableDatesRequest r, CancellationToken ct)
    {
        var id = await MyVendorIdAsync(ct) ?? throw new NotFoundException("Vendor profile", "me");
        var wanted = r.Dates.Where(d => d >= Today).Distinct().ToHashSet();
        var existing = await Db.VendorUnavailableDates.Where(d => d.VendorId == id).ToListAsync(ct);
        foreach (var d in existing.Where(d => !wanted.Contains(d.Date))) d.Deactivate(CurrentUser.UserId, "Date freed", UtcNow);
        foreach (var d in wanted.Where(d => existing.All(e => e.Date != d))) Db.VendorUnavailableDates.Add(new VendorUnavailableDate { VendorId = id, Date = d });
        await Db.SaveChangesAsync(ct);
        return wanted.OrderBy(d => d).ToList();
    }

    public Task<PagedResult<AdminVendorDto>> AdminListAsync(VendorQuery q, CancellationToken ct)
    {
        var query = Db.Vendors.AsNoTracking().WithInactive(q.IncludeInactive);
        if (!string.IsNullOrWhiteSpace(q.Search)) query = query.Where(v => v.Name.Contains(q.Search) || v.Owner.Email.Contains(q.Search));
        if (q.Verification is { } status) query = query.Where(v => v.Verification == status);
        return query.OrderByDescending(v => v.CreatedAtUtc)
            .Select(v => new AdminVendorDto(v.Id, v.Slug, v.Name, v.Owner.Email, v.ServiceType.Name, v.District, v.Verification, v.Membership, v.IsFeatured, v.Status, v.IsActiveStatus, v.CreatedAtUtc))
            .ToPagedAsync(q, ct);
    }

    public async Task DecideVerificationAsync(Guid id, VerificationDecisionRequest r, CancellationToken ct)
    {
        var vendor = await Db.Vendors.GetOrThrowAsync(id, ct);
        vendor.Verification = r.Status;
        vendor.VerificationNote = r.Note;
        var text = r.Status switch
        {
            VerificationStatus.Verified => "Your business is now verified. A Verified badge shows on your profile.",
            VerificationStatus.Rejected => $"We couldn't verify your business: {r.Note}",
            _ => $"Your verification status changed to {r.Status}.",
        };
        notifications.Notify(vendor.OwnerUserId, NotificationType.System, "Verification update", text, "/vendor/profile");
        await Db.SaveChangesAsync(ct);
    }

    public async Task SetFeaturedAsync(Guid id, SetFeaturedRequest r, CancellationToken ct)
    {
        var vendor = await Db.Vendors.GetOrThrowAsync(id, ct);
        vendor.IsFeatured = r.IsFeatured;
        await Db.SaveChangesAsync(ct);
    }

    public async Task SetStatusAsync(Guid id, SetVendorStatusRequest r, CancellationToken ct)
    {
        var vendor = await Db.Vendors.GetOrThrowAsync(id, ct);
        if (vendor.Status == AccountStatus.PendingPayment && r.Status == AccountStatus.Active)
            throw new BusinessRuleException("This profile is waiting for its plan payment. Approve the payment proof (or mark the invoice paid) to activate it.");
        vendor.Status = r.Status;
        notifications.Notify(vendor.OwnerUserId, NotificationType.System, $"Business profile {r.Status.ToString().ToLowerInvariant()}", r.Reason, "/vendor/profile");
        await Db.SaveChangesAsync(ct);
    }

    public Task DeleteAsync(Guid id, string? reason, CancellationToken ct) =>
        SoftDeleteAsync<Vendor>(id, reason, v => Require(v.OwnerUserId == CurrentUser.UserId), ct);

    public Task RestoreVendorAsync(Guid id, CancellationToken ct) => RestoreAsync<Vendor>(id, ct);

    // ---------- helpers ----------

    private async Task ApplyAsync(Vendor v, SaveVendorRequest r, CancellationToken ct)
    {
        if (!await Db.ServiceTypes.AnyAsync(s => s.Id == r.ServiceTypeId, ct)) throw RequestValidationException.For(nameof(r.ServiceTypeId), "Choose a valid service type.");
        var wanted = r.CategoryIds.Distinct().ToHashSet();
        if (await Db.EventCategories.CountAsync(c => wanted.Contains(c.Id), ct) != wanted.Count) throw RequestValidationException.For(nameof(r.CategoryIds), "One or more event types do not exist.");

        v.Name = r.Name.Trim();
        v.Tagline = r.Tagline?.Trim();
        v.Description = r.Description?.Trim();
        v.LogoUrl = r.LogoUrl;
        v.CoverUrl = r.CoverUrl;
        v.ServiceTypeId = r.ServiceTypeId;
        v.Specialities = r.Specialities?.Select(s => s.Trim()).Where(s => s.Length > 0).Distinct().ToList() ?? [];
        v.District = r.District.Trim();
        v.Address = r.Address?.Trim();
        v.Phone = r.Phone?.Trim();
        v.Email = r.Email?.Trim();
        v.Website = r.Website?.Trim();
        v.InstagramUrl = r.InstagramUrl?.Trim();
        v.FacebookUrl = r.FacebookUrl?.Trim();
        v.YoutubeUrl = r.YoutubeUrl?.Trim();
        v.YearsExperience = r.YearsExperience;
        v.RegistrationNo = r.RegistrationNo?.Trim();
        v.OpeningHours = r.OpeningHours?.Trim();
        v.ServiceAreas = r.ServiceAreas?.Select(s => s.Trim()).Where(s => s.Length > 0).Distinct().ToList() ?? [];
        v.ResponseHours = r.ResponseHours;

        foreach (var old in v.Categories.Where(c => !wanted.Contains(c.CategoryId)).ToList()) { old.Deactivate(CurrentUser.UserId, "Category removed", UtcNow); }
        foreach (var cid in wanted.Where(cid => v.Categories.All(c => c.CategoryId != cid))) v.Categories.Add(new VendorCategory { VendorId = v.Id, CategoryId = cid });
    }

    private async Task<string> UniqueSlugAsync(string slug, Guid? exceptId, CancellationToken ct)
    {
        var candidate = slug;
        for (var i = 2; await Db.Vendors.IgnoreQueryFilters().AnyAsync(v => v.Slug == candidate && v.Id != exceptId, ct); i++) candidate = $"{slug}-{i}";
        return candidate;
    }

    private async Task<VendorDetailDto> DetailAsync(Guid id, bool publishedOnly, CancellationToken ct)
    {
        var summary = await ToSummary(Rows(Db.Vendors.AsNoTracking().IgnoreQueryFilters().Where(v => v.Id == id))).FirstAsync(ct);
        var v = await Db.Vendors.AsNoTracking().IgnoreQueryFilters().FirstAsync(x => x.Id == id, ct);
        var media = await Db.VendorMedia.AsNoTracking().Where(m => m.VendorId == id).OrderBy(m => m.SortOrder)
            .Select(m => new VendorMediaDto(m.Id, m.MediaType, m.Url, m.ThumbnailUrl, m.Title, m.DurationSeconds, m.SortOrder)).ToListAsync(ct);
        var faqs = await Db.VendorFaqs.AsNoTracking().Where(f => f.VendorId == id).OrderBy(f => f.SortOrder)
            .Select(f => new VendorFaqDto(f.Id, f.Question, f.Answer, f.SortOrder)).ToListAsync(ct);
        var dates = await Db.VendorUnavailableDates.AsNoTracking().Where(d => d.VendorId == id && d.Date >= Today).OrderBy(d => d.Date).Select(d => d.Date).ToListAsync(ct);
        var listings = await Db.Listings.AsNoTracking().Where(l => l.VendorId == id && (!publishedOnly || l.Status == ListingStatus.Published)).OrderBy(l => l.Title)
            .Select(l => new ListingCardDto(l.Id, l.Slug, l.Title, l.ImageUrl, l.Packages.Min(p => (decimal?)p.Price), l.DiscountPercent, l.Status)).ToListAsync(ct);
        var reviews = Db.Reviews.AsNoTracking().Where(r => r.VendorId == id && r.Status == ReviewStatus.Published);
        var sub = await reviews.GroupBy(_ => 1).Select(g => new SubRatingsDto(g.Average(r => (double)r.QualityRating), g.Average(r => (double)r.CommunicationRating),
            g.Average(r => (double)r.ValueRating), g.Average(r => (double)r.ProfessionalismRating))).FirstOrDefaultAsync(ct) ?? new SubRatingsDto(0, 0, 0, 0);
        var breakdown = await reviews.GroupBy(r => r.Rating).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, ct);
        for (var star = 1; star <= 5; star++) breakdown.TryAdd(star, 0);

        return new VendorDetailDto(summary, v.Description, v.Address, v.Phone, v.Email, v.Website, v.InstagramUrl, v.FacebookUrl, v.YoutubeUrl, v.OpeningHours,
            v.ServiceAreas, v.ResponseHours, media, faqs, dates, listings,
            new SubRatingsDto(Math.Round(sub.Quality, 1), Math.Round(sub.Communication, 1), Math.Round(sub.Value, 1), Math.Round(sub.Professionalism, 1)), breakdown);
    }

    private async Task<MyVendorDto> MyDtoAsync(Guid id, CancellationToken ct)
    {
        var detail = await DetailAsync(id, publishedOnly: false, ct);
        var v = await Db.Vendors.AsNoTracking().FirstAsync(x => x.Id == id, ct);
        var images = detail.Media.Count(m => m.MediaType == MediaType.Image);
        var checks = new (bool Ok, string Label)[]
        {
            (!string.IsNullOrWhiteSpace(v.LogoUrl), "Business logo"), (!string.IsNullOrWhiteSpace(v.CoverUrl), "Cover image"),
            ((v.Description ?? "").Length >= 80, "Business description (80+ characters)"), (images >= 6, "At least 6 portfolio images"),
            (detail.Faqs.Count >= 1, "Frequently asked questions"), (!string.IsNullOrWhiteSpace(v.InstagramUrl ?? v.FacebookUrl ?? v.YoutubeUrl), "Social media links"),
            (!string.IsNullOrWhiteSpace(v.Phone) && !string.IsNullOrWhiteSpace(v.Email), "Contact details"), (detail.Summary.CategoryIds.Count > 0, "Event categories served"),
            (detail.Listings.Any(l => l.Status == ListingStatus.Published), "A published listing"),
        };
        var percent = (int)Math.Round(100.0 * checks.Count(c => c.Ok) / checks.Length);
        return new MyVendorDto(detail, v.Verification, v.VerificationNote, v.Membership, v.Status, v.ProfileViews, v.RegistrationNo, percent, checks.Where(c => !c.Ok).Select(c => c.Label).ToList());
    }
}
