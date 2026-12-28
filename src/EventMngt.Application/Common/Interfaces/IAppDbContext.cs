using EventMngt.Domain.Entities.Billing;
using EventMngt.Domain.Entities.Bookings;
using EventMngt.Domain.Entities.Catalog;
using EventMngt.Domain.Entities.Engagement;
using EventMngt.Domain.Entities.Gamification;
using EventMngt.Domain.Entities.Identity;
using EventMngt.Domain.Entities.Listings;
using EventMngt.Domain.Entities.Logging;
using EventMngt.Domain.Entities.Messaging;
using EventMngt.Domain.Entities.Planning;
using EventMngt.Domain.Entities.Promotions;
using EventMngt.Domain.Entities.Reviews;
using EventMngt.Domain.Entities.Site;
using EventMngt.Domain.Entities.Vendors;
using Microsoft.EntityFrameworkCore;

namespace EventMngt.Application.Common.Interfaces;

/// <summary>The EF Core context as the application sees it (unit of work + repositories).</summary>
public interface IAppDbContext
{
    DbSet<User> Users { get; }
    DbSet<Role> Roles { get; }
    DbSet<UserRole> UserRoles { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<UserToken> UserTokens { get; }
    DbSet<UserPreferredCategory> UserPreferredCategories { get; }

    DbSet<EventCategory> EventCategories { get; }
    DbSet<ServiceType> ServiceTypes { get; }

    DbSet<Vendor> Vendors { get; }
    DbSet<VendorCategory> VendorCategories { get; }
    DbSet<VendorMedia> VendorMedia { get; }
    DbSet<VendorFaq> VendorFaqs { get; }
    DbSet<VendorUnavailableDate> VendorUnavailableDates { get; }

    DbSet<Listing> Listings { get; }
    DbSet<ListingPackage> ListingPackages { get; }
    DbSet<ListingCategory> ListingCategories { get; }
    DbSet<ListingModerationLog> ListingModerationLogs { get; }

    DbSet<Booking> Bookings { get; }
    DbSet<BookingStatusHistory> BookingStatusHistory { get; }

    DbSet<Review> Reviews { get; }
    DbSet<ReviewVote> ReviewVotes { get; }
    DbSet<ReviewReport> ReviewReports { get; }

    DbSet<CustomerEvent> CustomerEvents { get; }
    DbSet<EventTask> EventTasks { get; }
    DbSet<EventGuest> EventGuests { get; }
    DbSet<EventBudgetItem> EventBudgetItems { get; }
    DbSet<EventShortlistedVendor> EventShortlistedVendors { get; }

    DbSet<WishlistItem> WishlistItems { get; }
    DbSet<SavedComparison> SavedComparisons { get; }
    DbSet<SavedComparisonVendor> SavedComparisonVendors { get; }

    DbSet<Conversation> Conversations { get; }
    DbSet<Message> Messages { get; }
    DbSet<MessageAttachment> MessageAttachments { get; }
    DbSet<Notification> Notifications { get; }

    DbSet<Offer> Offers { get; }
    DbSet<Advertisement> Advertisements { get; }

    DbSet<PointRule> PointRules { get; }
    DbSet<Level> Levels { get; }
    DbSet<Badge> Badges { get; }
    DbSet<UserBadge> UserBadges { get; }
    DbSet<Challenge> Challenges { get; }
    DbSet<Reward> Rewards { get; }
    DbSet<PointsTransaction> PointsTransactions { get; }
    DbSet<Redemption> Redemptions { get; }

    DbSet<Invoice> Invoices { get; }
    DbSet<PaymentSubmission> PaymentSubmissions { get; }
    DbSet<ContactEnquiry> ContactEnquiries { get; }
    DbSet<Faq> Faqs { get; }
    DbSet<SiteSetting> SiteSettings { get; }

    DbSet<AuditLog> AuditLogs { get; }
    DbSet<ApiRequestLog> ApiRequestLogs { get; }
    DbSet<ErrorLog> ErrorLogs { get; }
    DbSet<LoginHistory> LoginHistory { get; }
    DbSet<SystemLog> SystemLogs { get; }

    DbSet<T> Set<T>() where T : class;
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
