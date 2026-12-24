using EventMngt.Domain.Common;

namespace EventMngt.Domain.Entities.Identity;

/// <summary>Only a SHA-256 hash of the token is stored. Tokens rotate on every refresh; reusing an old one revokes the whole family.</summary>
public class RefreshToken : BaseEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public string TokenHash { get; set; } = string.Empty;
    public Guid FamilyId { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public string? CreatedByIp { get; set; }
    public string? UserAgent { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
    public string? RevokedByIp { get; set; }
    public string? RevokeReason { get; set; }
    public string? ReplacedByTokenHash { get; set; }

    public bool IsUsable(DateTime nowUtc) => RevokedAtUtc is null && ExpiresAtUtc > nowUtc && IsActiveStatus;
}
