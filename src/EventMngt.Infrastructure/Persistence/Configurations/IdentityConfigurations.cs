using EventMngt.Domain.Entities.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EventMngt.Infrastructure.Persistence.Configurations;

internal static class Filters
{
    /// <summary>Unique only among active rows, so a removed link can be added again later.</summary>
    public const string Active = "[IsActiveStatus] = 1";
}

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.Property(x => x.Email).HasMaxLength(256).IsRequired();
        b.Property(x => x.NormalizedEmail).HasMaxLength(256).IsRequired();
        b.HasIndex(x => x.NormalizedEmail).IsUnique();
        b.Property(x => x.PhoneNumber).HasMaxLength(20);
        b.Property(x => x.PasswordHash).HasMaxLength(256).IsRequired();
        b.Property(x => x.SecurityStamp).HasMaxLength(64).IsRequired();
        b.Property(x => x.Location).HasMaxLength(100);
        b.Property(x => x.Bio).HasMaxLength(300);
        b.Property(x => x.ReferralCode).HasMaxLength(20).IsRequired();
        b.HasIndex(x => x.ReferralCode).IsUnique();
        b.OwnsOne(x => x.NotificationPreferences, o =>
        {
            o.Property(p => p.Email).HasColumnName("NotifyEmail").HasDefaultValue(true);
            o.Property(p => p.Sms).HasColumnName("NotifySms").HasDefaultValue(false);
            o.Property(p => p.Push).HasColumnName("NotifyPush").HasDefaultValue(true);
            o.Property(p => p.Offers).HasColumnName("NotifyOffers").HasDefaultValue(true);
            o.Property(p => p.Reminders).HasColumnName("NotifyReminders").HasDefaultValue(true);
        });
        b.OwnsOne(x => x.PrivacyPreferences, o =>
        {
            o.Property(p => p.PublicProfile).HasColumnName("PrivacyPublicProfile").HasDefaultValue(true);
            o.Property(p => p.ShowReviewName).HasColumnName("PrivacyShowReviewName").HasDefaultValue(true);
            o.Property(p => p.ShareActivity).HasColumnName("PrivacyShareActivity").HasDefaultValue(false);
        });
        b.Navigation(x => x.NotificationPreferences).IsRequired();
        b.Navigation(x => x.PrivacyPreferences).IsRequired();
        b.HasOne<User>().WithMany().HasForeignKey(x => x.ReferredByUserId);
    }
}

public sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> b)
    {
        b.Property(x => x.Name).HasMaxLength(50).IsRequired();
        b.Property(x => x.NormalizedName).HasMaxLength(50).IsRequired();
        b.HasIndex(x => x.NormalizedName).IsUnique();
    }
}

public sealed class UserRoleConfiguration : IEntityTypeConfiguration<UserRole>
{
    public void Configure(EntityTypeBuilder<UserRole> b)
    {
        b.HasIndex(x => new { x.UserId, x.RoleId }).IsUnique().HasFilter(Filters.Active);
        b.HasOne(x => x.User).WithMany(u => u.UserRoles).HasForeignKey(x => x.UserId);
        b.HasOne(x => x.Role).WithMany(r => r.UserRoles).HasForeignKey(x => x.RoleId);
    }
}

public sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> b)
    {
        b.Property(x => x.TokenHash).HasMaxLength(128).IsRequired();
        b.HasIndex(x => x.TokenHash).IsUnique();
        b.HasIndex(x => x.FamilyId);
        b.Property(x => x.ReplacedByTokenHash).HasMaxLength(128);
        b.Property(x => x.CreatedByIp).HasMaxLength(64);
        b.Property(x => x.RevokedByIp).HasMaxLength(64);
        b.Property(x => x.RevokeReason).HasMaxLength(200);
        b.Property(x => x.UserAgent).HasMaxLength(512);
        b.HasOne(x => x.User).WithMany(u => u.RefreshTokens).HasForeignKey(x => x.UserId);
    }
}

public sealed class UserTokenConfiguration : IEntityTypeConfiguration<UserToken>
{
    public void Configure(EntityTypeBuilder<UserToken> b)
    {
        b.Property(x => x.TokenHash).HasMaxLength(128).IsRequired();
        b.HasIndex(x => new { x.UserId, x.Purpose, x.TokenHash });
    }
}

public sealed class UserPreferredCategoryConfiguration : IEntityTypeConfiguration<UserPreferredCategory>
{
    public void Configure(EntityTypeBuilder<UserPreferredCategory> b)
    {
        b.HasIndex(x => new { x.UserId, x.CategoryId }).IsUnique().HasFilter(Filters.Active);
        b.HasOne(x => x.User).WithMany(u => u.PreferredCategories).HasForeignKey(x => x.UserId);
    }
}
