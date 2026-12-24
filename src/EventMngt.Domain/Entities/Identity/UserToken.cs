using EventMngt.Domain.Common;
using EventMngt.Domain.Enums;

namespace EventMngt.Domain.Entities.Identity;

/// <summary>One-time tokens for email confirmation and password reset (hash only, short expiry).</summary>
public class UserToken : BaseEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public TokenPurpose Purpose { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? UsedAtUtc { get; set; }
}

public class UserPreferredCategory : BaseEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public Guid CategoryId { get; set; }
    public Catalog.EventCategory Category { get; set; } = null!;
}
