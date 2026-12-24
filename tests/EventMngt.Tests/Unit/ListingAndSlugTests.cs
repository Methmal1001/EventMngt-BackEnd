using EventMngt.Application.Common.Extensions;
using EventMngt.Domain.Common;
using EventMngt.Domain.Entities.Listings;
using EventMngt.Domain.Enums;

namespace EventMngt.Tests.Unit;

public class ListingTests
{
    private static readonly DateTime Now = new(2027, 1, 10, 9, 0, 0, DateTimeKind.Utc);

    private static Listing WithPackage() => new() { Packages = { new ListingPackage { Name = "Basic", Tier = PackageTier.Basic } } };

    [Fact]
    public void Draft_needs_a_package_before_submitting() =>
        Assert.Throws<BusinessRuleException>(() => new Listing().Submit(Now));

    [Fact]
    public void Approve_publishes()
    {
        var l = WithPackage();
        l.Submit(Now);
        l.Review(ModerationAction.Approved, null, Now);
        Assert.Equal(ListingStatus.Published, l.Status);
    }

    [Fact]
    public void Reject_without_note_fails_and_leaves_status_unchanged()
    {
        var l = WithPackage();
        l.Submit(Now);
        Assert.Throws<BusinessRuleException>(() => l.Review(ModerationAction.Rejected, " ", Now));
        Assert.Equal(ListingStatus.PendingReview, l.Status);
    }

    [Fact]
    public void Only_pending_listings_can_be_approved() =>
        Assert.Throws<BusinessRuleException>(() => WithPackage().Review(ModerationAction.Approved, null, Now));
}

public class SoftDeleteTests
{
    [Fact]
    public void Deactivate_and_restore_flip_IsActiveStatus()
    {
        var l = new Listing();
        var by = Guid.NewGuid();
        var now = DateTime.UtcNow;
        l.Deactivate(by, "duplicate", now);
        Assert.False(l.IsActiveStatus);
        Assert.Equal(by, l.DeactivatedBy);
        Assert.Equal("duplicate", l.DeactivationReason);

        l.Restore();
        Assert.True(l.IsActiveStatus);
        Assert.Null(l.DeactivatedAtUtc);
    }
}

public class SlugTests
{
    [Theory]
    [InlineData("Bloom & Bough Florals", "bloom-bough-florals")]
    [InlineData("  Café Déjà Vu  ", "cafe-deja-vu")]
    [InlineData("Wedding---Day!!", "wedding-day")]
    [InlineData("123 Studio", "123-studio")]
    public void Builds_clean_slugs(string input, string expected) => Assert.Equal(expected, Slug.From(input));
}
