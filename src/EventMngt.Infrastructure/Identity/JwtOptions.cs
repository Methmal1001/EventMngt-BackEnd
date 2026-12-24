using System.ComponentModel.DataAnnotations;

namespace EventMngt.Infrastructure.Identity;

public sealed class JwtOptions
{
    public const string Section = "Jwt";

    [Required] public string Issuer { get; set; } = "EventMngt.Api";
    [Required] public string Audience { get; set; } = "EventMngt.Client";
    /// <summary>HMAC-SHA256 signing key, at least 32 characters. Set it with user-secrets or the Jwt__Key environment variable; never commit it.</summary>
    public string Key { get; set; } = string.Empty;
    [Range(1, 120)] public int AccessTokenMinutes { get; set; } = 15;
    [Range(1, 90)] public int RefreshTokenDays { get; set; } = 7;
}
