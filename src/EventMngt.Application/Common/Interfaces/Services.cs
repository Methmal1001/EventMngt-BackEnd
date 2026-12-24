using EventMngt.Domain.Entities.Identity;

namespace EventMngt.Application.Common.Interfaces;

/// <summary>The signed-in caller, read from the JWT and the HTTP request.</summary>
public interface ICurrentUser
{
    Guid? UserId { get; }
    string? Email { get; }
    IReadOnlyCollection<string> Roles { get; }
    bool IsAuthenticated { get; }
    bool IsAdmin { get; }
    string? IpAddress { get; }
    string? UserAgent { get; }
    string? CorrelationId { get; }
    Guid RequireUserId();
}

public sealed record AccessToken(string Token, DateTime ExpiresAtUtc);

public interface ITokenService
{
    AccessToken CreateAccessToken(User user, IEnumerable<string> roles);
    /// <summary>A cryptographically random token to hand to the client.</summary>
    string CreateRandomToken();
    /// <summary>SHA-256 hash used to store tokens.</summary>
    string Hash(string token);
    TimeSpan RefreshTokenLifetime { get; }
}

public enum PasswordCheck { Failed, Success, SuccessRehashNeeded }

public interface IPasswordService
{
    string Hash(User user, string password);
    PasswordCheck Verify(User user, string password);
}

/// <summary>Sends email. The development implementation only writes the message to the log.</summary>
public interface IEmailSender
{
    Task SendAsync(string to, string subject, string body, CancellationToken ct = default);
}
