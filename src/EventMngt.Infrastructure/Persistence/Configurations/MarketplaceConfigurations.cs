using EventMngt.Domain.Entities.Billing;
using EventMngt.Domain.Entities.Bookings;
using EventMngt.Domain.Entities.Catalog;
using EventMngt.Domain.Entities.Engagement;
using EventMngt.Domain.Entities.Gamification;
using EventMngt.Domain.Entities.Identity;
using EventMngt.Domain.Entities.Listings;
using EventMngt.Domain.Entities.Messaging;
using EventMngt.Domain.Entities.Planning;
using EventMngt.Domain.Entities.Promotions;
using EventMngt.Domain.Entities.Reviews;
using EventMngt.Domain.Entities.Site;
using EventMngt.Domain.Entities.Vendors;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EventMngt.Infrastructure.Persistence.Configurations;

public sealed class EventCategoryConfiguration : IEntityTypeConfiguration<EventCategory>
{
    public void Configure(EntityTypeBuilder<EventCategory> b)
    {
        b.Property(x => x.Slug).HasMaxLength(120).IsRequired();
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.HasIndex(x => x.Slug).IsUnique();
    }
}

public sealed class ServiceTypeConfiguration : IEntityTypeConfiguration<ServiceType>
{
    public void Configure(EntityTypeBuilder<ServiceType> b)
    {
        b.Property(x => x.Slug).HasMaxLength(120).IsRequired();
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.Property(x => x.ShortDescription).HasMaxLength(300);
        b.Property(x => x.Icon).HasMaxLength(60);
        b.HasIndex(x => x.Slug).IsUnique();
    }
}

public sealed class VendorConfiguration : IEntityTypeConfiguration<Vendor>
{
    public void Configure(EntityTypeBuilder<Vendor> b)
    {
        b.Property(x => x.Slug).HasMaxLength(140).IsRequired();
        b.Property(x => x.Name).HasMaxLength(120).IsRequired();
        b.Property(x => x.Tagline).HasMaxLength(160);
        b.Property(x => x.District).HasMaxLength(60).IsRequired();
        b.Property(x => x.Phone).HasMaxLength(20);
        b.Property(x => x.Email).HasMaxLength(256);
        b.Property(x => x.RegistrationNo).HasMaxLength(60);
        b.Property(x => x.OpeningHours).HasMaxLength(200);
        b.Property(x => x.Website).HasMaxLength(300);
        b.HasIndex(x => x.Slug).IsUnique();
        b.HasIndex(x => x.OwnerUserId).IsUnique().HasFilter(Filters.Active);
        b.HasIndex(x => new { x.ServiceTypeId, x.Status });
        b.HasIndex(x => x.District);
        b.HasOne(x => x.Owner).WithMany().HasForeignKey(x => x.OwnerUserId);
    }
}

public sealed class VendorCategoryConfiguration : IEntityTypeConfiguration<VendorCategory>
{
    public void Configure(EntityTypeBuilder<VendorCategory> b) => b.HasIndex(x => new { x.VendorId, x.CategoryId }).IsUnique().HasFilter(Filters.Active);
}

public sealed class VendorUnavailableDateConfiguration : IEntityTypeConfiguration<VendorUnavailableDate>
{
    public void Configure(EntityTypeBuilder<VendorUnavailableDate> b) => b.HasIndex(x => new { x.VendorId, x.Date }).IsUnique().HasFilter(Filters.Active);
}

public sealed class ListingConfiguration : IEntityTypeConfiguration<Listing>
{
    public void Configure(EntityTypeBuilder<Listing> b)
    {
        b.Property(x => x.Slug).HasMaxLength(170).IsRequired();
        b.Property(x => x.Title).HasMaxLength(150).IsRequired();
        b.Property(x => x.ModerationNote).HasMaxLength(1000);
        b.Property(x => x.AdminNotes).HasMaxLength(2000);
        b.HasIndex(x => x.Slug).IsUnique();
        b.HasIndex(x => new { x.VendorId, x.Status });
        b.HasIndex(x => new { x.Status, x.SubmittedAtUtc });
    }
}

public sealed class ListingPackageConfiguration : IEntityTypeConfiguration<ListingPackage>
{
    public void Configure(EntityTypeBuilder<ListingPackage> b)
    {
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.HasIndex(x => new { x.ListingId, x.Tier }).IsUnique().HasFilter(Filters.Active);
    }
}

public sealed class ListingCategoryConfiguration : IEntityTypeConfiguration<ListingCategory>
{
    public void Configure(EntityTypeBuilder<ListingCategory> b) => b.HasIndex(x => new { x.ListingId, x.CategoryId }).IsUnique().HasFilter(Filters.Active);
}

public sealed class ListingModerationLogConfiguration : IEntityTypeConfiguration<ListingModerationLog>
{
    public void Configure(EntityTypeBuilder<ListingModerationLog> b)
    {
        b.Property(x => x.Note).HasMaxLength(1000);
        b.Property(x => x.ActorName).HasMaxLength(120);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.ActorUserId);
    }
}

public sealed class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> b)
    {
        b.Property(x => x.Reference).HasMaxLength(30).IsRequired();
        b.Property(x => x.Location).HasMaxLength(150).IsRequired();
        b.Property(x => x.QuoteMessage).HasMaxLength(3000);
        b.HasIndex(x => x.Reference).IsUnique();
        b.HasIndex(x => new { x.CustomerId, x.Status });
        b.HasIndex(x => new { x.VendorId, x.Status });
        b.HasIndex(x => x.EventDate);
        b.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId);
    }
}

public sealed class BookingStatusHistoryConfiguration : IEntityTypeConfiguration<BookingStatusHistory>
{
    public void Configure(EntityTypeBuilder<BookingStatusHistory> b)
    {
        b.Property(x => x.Note).HasMaxLength(500);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.ActorUserId);
    }
}

public sealed class ReviewConfiguration : IEntityTypeConfiguration<Review>
{
    public void Configure(EntityTypeBuilder<Review> b)
    {
        b.Property(x => x.Title).HasMaxLength(120).IsRequired();
        b.Property(x => x.VendorReplyBody).HasMaxLength(2000);
        // One review per booking, ever (deleted reviews still count), so a booking can't be reviewed twice.
        b.HasIndex(x => x.BookingId).IsUnique();
        b.HasIndex(x => new { x.VendorId, x.Status });
        b.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId);
        b.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Reviews_Rating", "[Rating] BETWEEN 1 AND 5");
            t.HasCheckConstraint("CK_Reviews_SubRatings", "[QualityRating] BETWEEN 1 AND 5 AND [CommunicationRating] BETWEEN 1 AND 5 AND [ValueRating] BETWEEN 1 AND 5 AND [ProfessionalismRating] BETWEEN 1 AND 5");
        });
    }
}

public sealed class ReviewVoteConfiguration : IEntityTypeConfiguration<ReviewVote>
{
    public void Configure(EntityTypeBuilder<ReviewVote> b)
    {
        b.HasIndex(x => new { x.ReviewId, x.UserId }).IsUnique().HasFilter(Filters.Active);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.UserId);
    }
}

public sealed class ReviewReportConfiguration : IEntityTypeConfiguration<ReviewReport>
{
    public void Configure(EntityTypeBuilder<ReviewReport> b)
    {
        b.HasIndex(x => new { x.ReviewId, x.ReporterUserId }).IsUnique().HasFilter(Filters.Active);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.ReporterUserId);
    }
}

public sealed class CustomerEventConfiguration : IEntityTypeConfiguration<CustomerEvent>
{
    public void Configure(EntityTypeBuilder<CustomerEvent> b)
    {
        b.Property(x => x.Name).HasMaxLength(120).IsRequired();
        b.Property(x => x.Location).HasMaxLength(150);
        b.HasIndex(x => new { x.CustomerId, x.EventDate });
    }
}

public sealed class EventTaskConfiguration : IEntityTypeConfiguration<EventTask>
{
    public void Configure(EntityTypeBuilder<EventTask> b)
    {
        b.Property(x => x.Title).HasMaxLength(200).IsRequired();
        b.HasOne<ServiceType>().WithMany().HasForeignKey(x => x.ServiceTypeId);
    }
}

public sealed class EventShortlistedVendorConfiguration : IEntityTypeConfiguration<EventShortlistedVendor>
{
    public void Configure(EntityTypeBuilder<EventShortlistedVendor> b) => b.HasIndex(x => new { x.CustomerEventId, x.VendorId }).IsUnique().HasFilter(Filters.Active);
}

public sealed class WishlistItemConfiguration : IEntityTypeConfiguration<WishlistItem>
{
    public void Configure(EntityTypeBuilder<WishlistItem> b) => b.HasIndex(x => new { x.UserId, x.VendorId }).IsUnique().HasFilter(Filters.Active);
}

public sealed class SavedComparisonConfiguration : IEntityTypeConfiguration<SavedComparison>
{
    public void Configure(EntityTypeBuilder<SavedComparison> b) => b.Property(x => x.Name).HasMaxLength(60).IsRequired();
}

public sealed class ConversationConfiguration : IEntityTypeConfiguration<Conversation>
{
    public void Configure(EntityTypeBuilder<Conversation> b)
    {
        b.Property(x => x.Subject).HasMaxLength(150).IsRequired();
        b.HasIndex(x => new { x.CustomerId, x.VendorId }).IsUnique().HasFilter(Filters.Active);
        b.HasIndex(x => x.LastMessageAtUtc);
    }
}

public sealed class MessageConfiguration : IEntityTypeConfiguration<Message>
{
    public void Configure(EntityTypeBuilder<Message> b)
    {
        b.HasIndex(x => new { x.ConversationId, x.CreatedAtUtc });
        b.HasOne<User>().WithMany().HasForeignKey(x => x.SenderUserId);
    }
}

public sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> b)
    {
        b.Property(x => x.Title).HasMaxLength(200).IsRequired();
        b.Property(x => x.Link).HasMaxLength(300);
        b.HasOne(x => x.Recipient).WithMany().HasForeignKey(x => x.RecipientUserId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.RecipientUserId, x.IsRead, x.CreatedAtUtc });
    }
}

public sealed class OfferConfiguration : IEntityTypeConfiguration<Offer>
{
    public void Configure(EntityTypeBuilder<Offer> b)
    {
        b.Property(x => x.Title).HasMaxLength(150).IsRequired();
        b.Property(x => x.Code).HasMaxLength(30);
        b.HasIndex(x => new { x.StartsAtUtc, x.EndsAtUtc });
        b.ToTable(t => t.HasCheckConstraint("CK_Offers_Dates", "[EndsAtUtc] > [StartsAtUtc]"));
    }
}

public sealed class AdvertisementConfiguration : IEntityTypeConfiguration<Advertisement>
{
    public void Configure(EntityTypeBuilder<Advertisement> b)
    {
        b.Property(x => x.Title).HasMaxLength(120).IsRequired();
        b.Property(x => x.Subtitle).HasMaxLength(200);
        b.Property(x => x.CallToAction).HasMaxLength(40);
        b.HasIndex(x => new { x.Placement, x.Status, x.StartsAtUtc, x.EndsAtUtc });
    }
}

public sealed class PointRuleConfiguration : IEntityTypeConfiguration<PointRule>
{
    public void Configure(EntityTypeBuilder<PointRule> b)
    {
        b.Property(x => x.Key).HasMaxLength(60).IsRequired();
        b.Property(x => x.Label).HasMaxLength(120).IsRequired();
        b.HasIndex(x => new { x.Key, x.Audience }).IsUnique();
    }
}

public sealed class PointsTransactionConfiguration : IEntityTypeConfiguration<PointsTransaction>
{
    public void Configure(EntityTypeBuilder<PointsTransaction> b)
    {
        b.Property(x => x.Action).HasMaxLength(60).IsRequired();
        b.Property(x => x.Reference).HasMaxLength(200).IsRequired();
        b.Property(x => x.Label).HasMaxLength(150).IsRequired();
        // The database itself refuses a second award for the same action and reference.
        b.HasIndex(x => new { x.UserId, x.Action, x.Reference }).IsUnique();
        b.HasIndex(x => new { x.UserId, x.CreatedAtUtc });
    }
}

public sealed class UserBadgeConfiguration : IEntityTypeConfiguration<UserBadge>
{
    public void Configure(EntityTypeBuilder<UserBadge> b) => b.HasIndex(x => new { x.UserId, x.BadgeId }).IsUnique().HasFilter(Filters.Active);
}

public sealed class RewardConfiguration : IEntityTypeConfiguration<Reward>
{
    public void Configure(EntityTypeBuilder<Reward> b)
    {
        b.Property(x => x.Title).HasMaxLength(120).IsRequired();
        b.ToTable(t => t.HasCheckConstraint("CK_Rewards_Stock", "[Stock] >= 0"));
    }
}

public sealed class RedemptionConfiguration : IEntityTypeConfiguration<Redemption>
{
    public void Configure(EntityTypeBuilder<Redemption> b)
    {
        b.Property(x => x.Code).HasMaxLength(30).IsRequired();
        b.HasIndex(x => x.Code).IsUnique();
    }
}

public sealed class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> b)
    {
        b.Property(x => x.Number).HasMaxLength(30).IsRequired();
        b.Property(x => x.Description).HasMaxLength(300).IsRequired();
        b.Property(x => x.PaymentNote).HasMaxLength(300);
        b.Property(x => x.VoidReason).HasMaxLength(300);
        b.HasIndex(x => x.Number).IsUnique();
        b.HasIndex(x => new { x.VendorId, x.Status });
    }
}

public sealed class PaymentSubmissionConfiguration : IEntityTypeConfiguration<PaymentSubmission>
{
    public void Configure(EntityTypeBuilder<PaymentSubmission> b)
    {
        b.Property(x => x.Reference).HasMaxLength(30).IsRequired();
        b.Property(x => x.BankReference).HasMaxLength(100);
        b.Property(x => x.PayerName).HasMaxLength(150).IsRequired();
        b.Property(x => x.PayerNote).HasMaxLength(500);
        b.Property(x => x.ProofStoragePath).HasMaxLength(400).IsRequired();
        b.Property(x => x.ProofFileName).HasMaxLength(200).IsRequired();
        b.Property(x => x.ProofContentType).HasMaxLength(60).IsRequired();
        b.Property(x => x.ProofOriginalContentType).HasMaxLength(60).IsRequired();
        b.Property(x => x.ProofUrl).HasMaxLength(500);
        b.Property(x => x.ProofSha256).HasMaxLength(64).IsRequired();
        b.Property(x => x.ReviewerName).HasMaxLength(150);
        b.Property(x => x.ReviewNote).HasMaxLength(500);
        b.HasIndex(x => x.Reference).IsUnique();
        b.HasIndex(x => new { x.Status, x.ReviewDueUtc });
        b.HasIndex(x => new { x.VendorId, x.Status });
        b.HasOne(x => x.Vendor).WithMany().HasForeignKey(x => x.VendorId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Invoice).WithMany().HasForeignKey(x => x.InvoiceId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ContactEnquiryConfiguration : IEntityTypeConfiguration<ContactEnquiry>
{
    public void Configure(EntityTypeBuilder<ContactEnquiry> b)
    {
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.Property(x => x.Email).HasMaxLength(256).IsRequired();
        b.Property(x => x.Phone).HasMaxLength(20);
        b.Property(x => x.Subject).HasMaxLength(150).IsRequired();
        b.HasIndex(x => new { x.Status, x.CreatedAtUtc });
        b.HasOne<User>().WithMany().HasForeignKey(x => x.UserId);
    }
}

public sealed class FaqConfiguration : IEntityTypeConfiguration<Faq>
{
    public void Configure(EntityTypeBuilder<Faq> b)
    {
        b.Property(x => x.Question).HasMaxLength(300).IsRequired();
        b.Property(x => x.GroupName).HasMaxLength(60).IsRequired();
    }
}

public sealed class SiteSettingConfiguration : IEntityTypeConfiguration<SiteSetting>
{
    public void Configure(EntityTypeBuilder<SiteSetting> b)
    {
        b.Property(x => x.Key).HasMaxLength(100).IsRequired();
        b.HasIndex(x => x.Key).IsUnique();
    }
}
