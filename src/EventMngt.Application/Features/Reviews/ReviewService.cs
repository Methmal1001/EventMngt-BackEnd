using EventMngt.Application.Common.Exceptions;
using EventMngt.Application.Common.Extensions;
using EventMngt.Application.Common.Interfaces;
using EventMngt.Application.Common.Models;
using EventMngt.Application.Features.Common;
using EventMngt.Application.Features.Gamification;
using EventMngt.Application.Features.Notifications;
using EventMngt.Domain.Common;
using EventMngt.Domain.Entities.Reviews;
using EventMngt.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EventMngt.Application.Features.Reviews;

public interface IReviewService
{
    Task<VendorReviewsDto> ForVendorAsync(Guid vendorId, ReviewQuery query, CancellationToken ct);
    Task<PagedResult<ReviewDto>> MineAsync(PageQuery query, CancellationToken ct);
    Task<ReviewDto> CreateAsync(CreateReviewRequest request, CancellationToken ct);
    Task VoteAsync(Guid id, VoteReviewRequest request, CancellationToken ct);
    Task ReportAsync(Guid id, ReportReviewRequest request, CancellationToken ct);
    Task<ReviewDto> ReplyAsync(Guid id, ReplyReviewRequest request, CancellationToken ct);
    Task<PagedResult<ReviewDto>> AdminListAsync(ReviewQuery query, CancellationToken ct);
    Task<ReviewDto> ModerateAsync(Guid id, ModerateReviewRequest request, CancellationToken ct);
    Task DeleteAsync(Guid id, string? reason, CancellationToken ct);
}

public sealed class ReviewService(IAppDbContext db, ICurrentUser currentUser, TimeProvider clock, INotificationService notifications, IGamificationService gamification)
    : ServiceBase(db, currentUser, clock), IReviewService
{
    /// <summary>Hide a review automatically once this many different people report it, until an admin looks.</summary>
    public const int AutoFlagReports = 3;

    private static readonly System.Linq.Expressions.Expression<Func<Review, ReviewDto>> ToDto = r => new ReviewDto(
        r.Id, r.VendorId, r.Vendor.Name, r.ListingId,
        r.Customer.PrivacyPreferences.ShowReviewName ? r.Customer.Name : r.Customer.Name.Substring(0, 1) + ".",
        r.Rating, r.QualityRating, r.CommunicationRating, r.ValueRating, r.ProfessionalismRating, r.Title, r.Body, r.Photos, r.Recommend, r.EventDate,
        true, r.Status, r.Votes.Count(v => v.IsHelpful), r.Votes.Count(v => !v.IsHelpful), r.VendorReplyBody, r.VendorRepliedAtUtc, r.Reports.Count, r.CreatedAtUtc, r.BookingId);

    public async Task<VendorReviewsDto> ForVendorAsync(Guid vendorId, ReviewQuery q, CancellationToken ct)
    {
        var published = Db.Reviews.AsNoTracking().Where(r => r.VendorId == vendorId && r.Status == ReviewStatus.Published);
        var count = await published.CountAsync(ct);
        var average = count == 0 ? 0 : await published.AverageAsync(r => (double)r.Rating, ct);
        var recommend = count == 0 ? 0 : (int)Math.Round(100.0 * await published.CountAsync(r => r.Recommend, ct) / count);
        var breakdown = await published.GroupBy(r => r.Rating).Select(g => new { g.Key, C = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.C, ct);
        for (var s = 1; s <= 5; s++) breakdown.TryAdd(s, 0);

        var list = q.Rating is { } stars ? published.Where(r => r.Rating == stars) : published;
        list = (q.SortBy?.ToLowerInvariant()) switch
        {
            "helpful" => list.OrderByDescending(r => r.Votes.Count(v => v.IsHelpful)),
            "highest" => list.OrderByDescending(r => r.Rating).ThenByDescending(r => r.CreatedAtUtc),
            "lowest" => list.OrderBy(r => r.Rating).ThenByDescending(r => r.CreatedAtUtc),
            _ => list.OrderByDescending(r => r.CreatedAtUtc),
        };
        var page = await list.Select(ToDto).ToPagedAsync(q, ct);
        return new VendorReviewsDto(new RatingSummaryDto(Math.Round(average, 1), count, breakdown, recommend), page);
    }

    public Task<PagedResult<ReviewDto>> MineAsync(PageQuery q, CancellationToken ct)
    {
        var me = CurrentUser.RequireUserId();
        return Db.Reviews.AsNoTracking().Where(r => r.CustomerId == me).OrderByDescending(r => r.CreatedAtUtc).Select(ToDto).ToPagedAsync(q, ct);
    }

    public async Task<ReviewDto> CreateAsync(CreateReviewRequest r, CancellationToken ct)
    {
        var me = CurrentUser.RequireUserId();
        var booking = await Db.Bookings.FirstOrDefaultAsync(b => b.Id == r.BookingId, ct) ?? throw new NotFoundException("Booking", r.BookingId);
        // Only the customer of a completed booking can review it, once: this is what makes reviews "verified".
        if (booking.CustomerId != me) throw new ForbiddenException("You can only review your own bookings.");
        if (booking.Status != BookingStatus.Completed) throw new BusinessRuleException("You can review a vendor once your booking is completed.");
        if (await Db.Reviews.IgnoreQueryFilters().AnyAsync(x => x.BookingId == booking.Id, ct)) throw new ConflictException("You have already reviewed this booking.");

        var review = new Review
        {
            VendorId = booking.VendorId, ListingId = booking.ListingId, CustomerId = me, BookingId = booking.Id, EventDate = booking.EventDate,
            QualityRating = r.Quality, CommunicationRating = r.Communication, ValueRating = r.Value, ProfessionalismRating = r.Professionalism,
            Rating = (int)Math.Round((r.Quality + r.Communication + r.Value + r.Professionalism) / 4.0, MidpointRounding.AwayFromZero),
            Title = r.Title.Trim(), Body = r.Body.Trim(), Photos = r.Photos ?? [], Recommend = r.Recommend,
        };
        Db.Reviews.Add(review);
        var vendorOwner = await Db.Vendors.Where(v => v.Id == booking.VendorId).Select(v => v.OwnerUserId).FirstAsync(ct);
        notifications.Notify(vendorOwner, NotificationType.Review, $"New {review.Rating}-star review", review.Title, "/vendor/reviews");
        // Points reward the review itself (one per completed booking), never its rating.
        await gamification.AwardAsync(me, "review_verified", booking.Id.ToString(), ct);
        await gamification.AwardAsync(vendorOwner, "review_verified_received", booking.Id.ToString(), ct);
        await Db.SaveChangesAsync(ct);
        return await Db.Reviews.AsNoTracking().Where(x => x.Id == review.Id).Select(ToDto).FirstAsync(ct);
    }

    public async Task VoteAsync(Guid id, VoteReviewRequest r, CancellationToken ct)
    {
        var me = CurrentUser.RequireUserId();
        var review = await Db.Reviews.GetOrThrowAsync(id, ct);
        if (review.CustomerId == me) throw new BusinessRuleException("You can't vote on your own review.");
        var vote = await Db.ReviewVotes.FirstOrDefaultAsync(v => v.ReviewId == id && v.UserId == me, ct);
        if (vote is null) Db.ReviewVotes.Add(new ReviewVote { ReviewId = id, UserId = me, IsHelpful = r.IsHelpful });
        else vote.IsHelpful = r.IsHelpful;
        await Db.SaveChangesAsync(ct);
    }

    public async Task ReportAsync(Guid id, ReportReviewRequest r, CancellationToken ct)
    {
        var me = CurrentUser.RequireUserId();
        var review = await Db.Reviews.Include(x => x.Reports).GetOrThrowAsync(id, ct);
        if (review.Reports.Any(x => x.ReporterUserId == me)) throw new ConflictException("You have already reported this review.");
        review.Reports.Add(new ReviewReport { ReviewId = id, ReporterUserId = me, Reason = r.Reason.Trim() });
        if (review.Reports.Count >= AutoFlagReports && review.Status == ReviewStatus.Published) review.Status = ReviewStatus.Flagged;
        await Db.SaveChangesAsync(ct);
    }

    public async Task<ReviewDto> ReplyAsync(Guid id, ReplyReviewRequest r, CancellationToken ct)
    {
        var vendorId = await MyVendorIdAsync(ct);
        var review = await Db.Reviews.GetOrThrowAsync(id, ct);
        if (review.VendorId != vendorId) throw new ForbiddenException("Only the reviewed vendor can reply.");
        review.VendorReplyBody = r.Body.Trim();
        review.VendorRepliedAtUtc = UtcNow;
        notifications.Notify(review.CustomerId, NotificationType.Review, "The vendor replied to your review", review.Title, "/customer/reviews");
        await gamification.AwardAsync(CurrentUser.RequireUserId(), "review_replied", review.Id.ToString(), ct);
        await Db.SaveChangesAsync(ct);
        return await Db.Reviews.AsNoTracking().Where(x => x.Id == id).Select(ToDto).FirstAsync(ct);
    }

    public Task<PagedResult<ReviewDto>> AdminListAsync(ReviewQuery q, CancellationToken ct)
    {
        var query = Db.Reviews.AsNoTracking().WithInactive(q.IncludeInactive);
        if (q.Status is { } status) query = query.Where(r => r.Status == status);
        if (q.ReportedOnly) query = query.Where(r => r.Reports.Any(x => !x.IsResolved));
        if (q.Rating is { } stars) query = query.Where(r => r.Rating == stars);
        if (!string.IsNullOrWhiteSpace(q.Search)) query = query.Where(r => r.Title.Contains(q.Search) || r.Body.Contains(q.Search) || r.Vendor.Name.Contains(q.Search));
        return query.OrderByDescending(r => r.CreatedAtUtc).Select(ToDto).ToPagedAsync(q, ct);
    }

    public async Task<ReviewDto> ModerateAsync(Guid id, ModerateReviewRequest r, CancellationToken ct)
    {
        var review = await Db.Reviews.Include(x => x.Reports).GetOrThrowAsync(id, ct);
        review.Status = r.Status;
        foreach (var report in review.Reports.Where(x => !x.IsResolved)) { report.IsResolved = true; report.ResolutionNote = r.Note; }
        if (r.Status == ReviewStatus.Hidden) notifications.Notify(review.CustomerId, NotificationType.Review, "Your review was hidden", r.Note ?? "It didn't meet our review guidelines.", "/customer/reviews");
        await Db.SaveChangesAsync(ct);
        return await Db.Reviews.AsNoTracking().Where(x => x.Id == id).Select(ToDto).FirstAsync(ct);
    }

    public Task DeleteAsync(Guid id, string? reason, CancellationToken ct)
    {
        var me = CurrentUser.UserId;
        return SoftDeleteAsync<Review>(id, reason, r => Require(r.CustomerId == me), ct);
    }
}
