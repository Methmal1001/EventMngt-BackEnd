using System.Linq.Expressions;
using EventMngt.Application.Common.Interfaces;
using EventMngt.Domain.Common;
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
using Microsoft.EntityFrameworkCore.Metadata;

namespace EventMngt.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IAppDbContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<UserToken> UserTokens => Set<UserToken>();
    public DbSet<UserPreferredCategory> UserPreferredCategories => Set<UserPreferredCategory>();
    public DbSet<EventCategory> EventCategories => Set<EventCategory>();
    public DbSet<ServiceType> ServiceTypes => Set<ServiceType>();
    public DbSet<Vendor> Vendors => Set<Vendor>();
    public DbSet<VendorCategory> VendorCategories => Set<VendorCategory>();
    public DbSet<VendorMedia> VendorMedia => Set<VendorMedia>();
    public DbSet<VendorFaq> VendorFaqs => Set<VendorFaq>();
    public DbSet<VendorUnavailableDate> VendorUnavailableDates => Set<VendorUnavailableDate>();
    public DbSet<Listing> Listings => Set<Listing>();
    public DbSet<ListingPackage> ListingPackages => Set<ListingPackage>();
    public DbSet<ListingCategory> ListingCategories => Set<ListingCategory>();
    public DbSet<ListingModerationLog> ListingModerationLogs => Set<ListingModerationLog>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<BookingStatusHistory> BookingStatusHistory => Set<BookingStatusHistory>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<ReviewVote> ReviewVotes => Set<ReviewVote>();
    public DbSet<ReviewReport> ReviewReports => Set<ReviewReport>();
    public DbSet<CustomerEvent> CustomerEvents => Set<CustomerEvent>();
    public DbSet<EventTask> EventTasks => Set<EventTask>();
    public DbSet<EventGuest> EventGuests => Set<EventGuest>();
    public DbSet<EventBudgetItem> EventBudgetItems => Set<EventBudgetItem>();
    public DbSet<EventShortlistedVendor> EventShortlistedVendors => Set<EventShortlistedVendor>();
    public DbSet<WishlistItem> WishlistItems => Set<WishlistItem>();
    public DbSet<SavedComparison> SavedComparisons => Set<SavedComparison>();
    public DbSet<SavedComparisonVendor> SavedComparisonVendors => Set<SavedComparisonVendor>();
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<MessageAttachment> MessageAttachments => Set<MessageAttachment>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<Offer> Offers => Set<Offer>();
    public DbSet<Advertisement> Advertisements => Set<Advertisement>();
    public DbSet<PointRule> PointRules => Set<PointRule>();
    public DbSet<Level> Levels => Set<Level>();
    public DbSet<Badge> Badges => Set<Badge>();
    public DbSet<UserBadge> UserBadges => Set<UserBadge>();
    public DbSet<Challenge> Challenges => Set<Challenge>();
    public DbSet<Reward> Rewards => Set<Reward>();
    public DbSet<PointsTransaction> PointsTransactions => Set<PointsTransaction>();
    public DbSet<Redemption> Redemptions => Set<Redemption>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<PaymentSubmission> PaymentSubmissions => Set<PaymentSubmission>();
    public DbSet<ContactEnquiry> ContactEnquiries => Set<ContactEnquiry>();
    public DbSet<Faq> Faqs => Set<Faq>();
    public DbSet<SiteSetting> SiteSettings => Set<SiteSetting>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<ApiRequestLog> ApiRequestLogs => Set<ApiRequestLog>();
    public DbSet<ErrorLog> ErrorLogs => Set<ErrorLog>();
    public DbSet<LoginHistory> LoginHistory => Set<LoginHistory>();
    public DbSet<SystemLog> SystemLogs => Set<SystemLog>();

    /// <summary>Column names whose text can be long (stored as nvarchar(max)). Other strings default to nvarchar(500).</summary>
    private static readonly string[] LongTextNames = ["Description", "Body", "Message", "Notes", "Requirements", "Values", "StackTrace", "Exception", "Properties", "Template", "Answer", "Columns", "Value"];

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        builder.Properties<decimal>().HavePrecision(18, 2);
        builder.Properties<decimal?>().HavePrecision(18, 2);
        // Every DateTime is stored in UTC. Mark values read back as UTC so the API sends "…Z" and browsers convert correctly.
        builder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
        builder.Properties<DateTime?>().HaveConversion<NullableUtcDateTimeConverter>();
    }

    private sealed class UtcDateTimeConverter() : Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<DateTime, DateTime>(
        v => v.Kind == DateTimeKind.Local ? v.ToUniversalTime() : v,
        v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

    private sealed class NullableUtcDateTimeConverter() : Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<DateTime?, DateTime?>(
        v => v.HasValue && v.Value.Kind == DateTimeKind.Local ? v.Value.ToUniversalTime() : v,
        v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        foreach (var entity in modelBuilder.Model.GetEntityTypes().Where(e => !e.IsOwned()).ToList())
        {
            var clr = entity.ClrType;
            var builder = modelBuilder.Entity(clr);

            if (typeof(BaseEntity).IsAssignableFrom(clr))
            {
                // Ids are created in code (Guid v7), so new child rows found through navigations must be inserted, not updated.
                builder.Property(nameof(BaseEntity.Id)).ValueGeneratedNever();
                builder.Property(nameof(BaseEntity.IsActiveStatus)).HasDefaultValue(true);
                builder.Property(nameof(BaseEntity.RowVersion)).IsRowVersion();
                builder.Property(nameof(BaseEntity.CreatedAtUtc)).HasDefaultValueSql("SYSUTCDATETIME()");
                builder.Property(nameof(BaseEntity.DeactivationReason)).HasMaxLength(500);
                builder.HasIndex(nameof(BaseEntity.IsActiveStatus));
                // Inactive (deleted) rows are hidden everywhere unless a query opts in with IgnoreQueryFilters().
                var p = Expression.Parameter(clr, "e");
                builder.HasQueryFilter(Expression.Lambda(Expression.Property(p, nameof(BaseEntity.IsActiveStatus)), p));
            }
            else if (typeof(LogEntity).IsAssignableFrom(clr))
            {
                builder.Property(nameof(LogEntity.IsActiveStatus)).HasDefaultValue(true);
                builder.Property(nameof(LogEntity.CreatedAtUtc)).HasDefaultValueSql("SYSUTCDATETIME()");
                builder.HasIndex(nameof(LogEntity.CreatedAtUtc));
            }

            foreach (var property in entity.GetProperties().ToList())
            {
                var type = Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType;
                if (type.IsEnum)
                {
                    // Enums are stored as readable text (e.g. 'PendingReview') rather than numbers.
                    builder.Property(property.Name).HasConversion<string>().HasMaxLength(40);
                }
                else if (type == typeof(string) && property.GetMaxLength() is null && property.GetColumnType() is null)
                {
                    var isLong = LongTextNames.Any(n => property.Name.EndsWith(n, StringComparison.Ordinal));
                    var isUrl = property.Name.EndsWith("Url", StringComparison.Ordinal) || property.Name.EndsWith("Link", StringComparison.Ordinal);
                    if (!isLong) builder.Property(property.Name).HasMaxLength(isUrl ? 1000 : 500);
                }
            }

            // Rows are never physically deleted, so no cascades (also avoids SQL Server multiple-cascade-path errors).
            foreach (var fk in entity.GetForeignKeys()) fk.DeleteBehavior = DeleteBehavior.Restrict;
        }
    }
}
