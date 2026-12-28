using EventMngt.Application.Common.Models;
using EventMngt.Domain.Enums;

namespace EventMngt.Application.Features.Reviews;

public sealed record ReviewDto(
    Guid Id, Guid VendorId, string VendorName, Guid? ListingId, string CustomerName, int Rating, int Quality, int Communication, int Value, int Professionalism,
    string Title, string Body, IReadOnlyList<string> Photos, bool Recommend, DateOnly EventDate, bool IsVerifiedBooking, ReviewStatus Status,
    int HelpfulCount, int NotHelpfulCount, string? VendorReply, DateTime? VendorRepliedAtUtc, int ReportCount, DateTime CreatedAtUtc, Guid BookingId);

public sealed record RatingSummaryDto(double Average, int Count, IReadOnlyDictionary<int, int> Breakdown, int RecommendPercent);
public sealed record VendorReviewsDto(RatingSummaryDto Summary, PagedResult<ReviewDto> Reviews);

public sealed record CreateReviewRequest(Guid BookingId, int Quality, int Communication, int Value, int Professionalism, string Title, string Body, List<string>? Photos, bool Recommend);
public sealed record VoteReviewRequest(bool IsHelpful);
public sealed record ReportReviewRequest(string Reason);
public sealed record ReplyReviewRequest(string Body);
public sealed record ModerateReviewRequest(ReviewStatus Status, string? Note);

public sealed class ReviewQuery : PageQuery
{
    public int? Rating { get; set; }
    public ReviewStatus? Status { get; set; }
    public bool ReportedOnly { get; set; }
}
