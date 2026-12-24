using EventMngt.Domain.Common;
using EventMngt.Domain.Enums;

namespace EventMngt.Domain.Entities.Identity;

public class User : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string NormalizedEmail { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string PasswordHash { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }
    public string? Location { get; set; }
    public string? Bio { get; set; }
    public List<string> Interests { get; set; } = [];
    public bool EmailConfirmed { get; set; }
    public AccountStatus Status { get; set; } = AccountStatus.Active;
    public int FailedLoginCount { get; set; }
    public DateTime? LockoutEndUtc { get; set; }
    public DateTime? LastLoginAtUtc { get; set; }
    /// <summary>Changes whenever credentials or roles change; tokens issued before are rejected.</summary>
    public string SecurityStamp { get; set; } = Guid.NewGuid().ToString("N");
    public string ReferralCode { get; set; } = string.Empty;
    public Guid? ReferredByUserId { get; set; }
    public NotificationPreferences NotificationPreferences { get; set; } = new();
    public PrivacyPreferences PrivacyPreferences { get; set; } = new();

    public ICollection<UserRole> UserRoles { get; set; } = [];
    public ICollection<RefreshToken> RefreshTokens { get; set; } = [];
    public ICollection<UserPreferredCategory> PreferredCategories { get; set; } = [];

    public bool IsLockedOut(DateTime nowUtc) => LockoutEndUtc.HasValue && LockoutEndUtc.Value > nowUtc;
}

/// <summary>Stored as columns on the Users table.</summary>
public class NotificationPreferences
{
    public bool Email { get; set; } = true;
    public bool Sms { get; set; }
    public bool Push { get; set; } = true;
    public bool Offers { get; set; } = true;
    public bool Reminders { get; set; } = true;
}

/// <summary>Stored as columns on the Users table.</summary>
public class PrivacyPreferences
{
    public bool PublicProfile { get; set; } = true;
    public bool ShowReviewName { get; set; } = true;
    public bool ShareActivity { get; set; }
}
