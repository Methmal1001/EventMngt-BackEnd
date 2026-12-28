using EventMngt.Application.Common.Exceptions;
using EventMngt.Application.Common.Interfaces;
using EventMngt.Application.Common.Models;
using EventMngt.Application.Features.Common;
using EventMngt.Application.Features.Gamification;
using EventMngt.Domain.Common;
using EventMngt.Domain.Entities.Identity;
using EventMngt.Domain.Entities.Logging;
using EventMngt.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EventMngt.Application.Features.Auth;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct);
    Task<AuthResponse> RefreshAsync(RefreshRequest request, CancellationToken ct);
    Task LogoutAsync(RefreshRequest request, CancellationToken ct);
    Task LogoutAllAsync(CancellationToken ct);
    Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken ct);
    Task ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken ct);
    Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct);
    Task ConfirmEmailAsync(ConfirmEmailRequest request, CancellationToken ct);
    Task ResendConfirmationAsync(CancellationToken ct);
    Task<AuthUserDto> MeAsync(CancellationToken ct);
}

public sealed class AuthService(
    IAppDbContext db,
    ICurrentUser currentUser,
    TimeProvider clock,
    ITokenService tokens,
    IPasswordService passwords,
    IEmailSender email,
    IGamificationService gamification,
    Microsoft.Extensions.Options.IOptions<AppUrlOptions> urls,
    ILogger<AuthService> logger) : ServiceBase(db, currentUser, clock), IAuthService
{
    public const int MaxFailedLogins = 5;
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan ResetTokenLifetime = TimeSpan.FromHours(1);
    private static readonly TimeSpan ConfirmTokenLifetime = TimeSpan.FromDays(2);

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct)
    {
        var normalized = Normalize(request.Email);
        if (await Db.Users.IgnoreQueryFilters().AnyAsync(u => u.NormalizedEmail == normalized, ct))
            throw new ConflictException("An account with this email already exists. Try logging in.");

        var roleName = request.Role == "vendor" ? RoleNames.Vendor : RoleNames.Customer;
        var role = await Db.Roles.FirstAsync(r => r.Name == roleName, ct);

        var user = new User
        {
            Name = request.Name.Trim(),
            Email = request.Email.Trim(),
            NormalizedEmail = normalized,
            PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim(),
            ReferralCode = await NewReferralCodeAsync(request.Name, ct),
        };
        user.PasswordHash = passwords.Hash(user, request.Password);
        user.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = role.Id });

        if (!string.IsNullOrWhiteSpace(request.ReferralCode))
        {
            var code = request.ReferralCode.Trim().ToUpperInvariant();
            var referrer = await Db.Users.FirstOrDefaultAsync(u => u.ReferralCode == code, ct);
            if (referrer is not null)
            {
                user.ReferredByUserId = referrer.Id;
                await gamification.AwardAsync(referrer.Id, "referral_joined", user.Id.ToString(), ct);
            }
        }

        Db.Users.Add(user);
        var confirmToken = AddUserToken(user, TokenPurpose.EmailConfirmation, ConfirmTokenLifetime);
        await Db.SaveChangesAsync(ct);

        await SendConfirmationAsync(user, confirmToken, ct);
        logger.LogInformation("New {Role} account registered: {UserId}", roleName, user.Id);
        return await IssueTokensAsync(user, familyId: Guid.NewGuid(), ct);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        var normalized = Normalize(request.Email);
        var user = await Db.Users.FirstOrDefaultAsync(u => u.NormalizedEmail == normalized, ct);

        if (user is null)
        {
            await RecordLoginAsync(null, request.Email, false, "Unknown email", ct);
            throw new UnauthorizedException("Email or password is incorrect.");
        }
        if (user.IsLockedOut(UtcNow))
        {
            await RecordLoginAsync(user.Id, request.Email, false, "Locked out", ct);
            throw new UnauthorizedException("Too many failed attempts. Try again in a few minutes or reset your password.");
        }
        if (user.Status != AccountStatus.Active)
        {
            await RecordLoginAsync(user.Id, request.Email, false, $"Account {user.Status}", ct);
            throw new UnauthorizedException(user.Status == AccountStatus.Suspended ? "This account is suspended. Contact support." : "This account is closed.");
        }

        var check = passwords.Verify(user, request.Password);
        if (check == PasswordCheck.Failed)
        {
            user.FailedLoginCount++;
            if (user.FailedLoginCount >= MaxFailedLogins)
            {
                user.LockoutEndUtc = UtcNow.Add(LockoutDuration);
                user.FailedLoginCount = 0;
                logger.LogWarning("Account {UserId} locked after repeated failed logins", user.Id);
            }
            await RecordLoginAsync(user.Id, request.Email, false, "Wrong password", ct);
            throw new UnauthorizedException("Email or password is incorrect.");
        }

        if (check == PasswordCheck.SuccessRehashNeeded) user.PasswordHash = passwords.Hash(user, request.Password);
        user.FailedLoginCount = 0;
        user.LockoutEndUtc = null;
        user.LastLoginAtUtc = UtcNow;
        Db.LoginHistory.Add(NewLoginRow(user.Id, request.Email, true, null));
        return await IssueTokensAsync(user, familyId: Guid.NewGuid(), ct);
    }

    public async Task<AuthResponse> RefreshAsync(RefreshRequest request, CancellationToken ct)
    {
        var hash = tokens.Hash(request.RefreshToken);
        var stored = await Db.RefreshTokens.Include(t => t.User).FirstOrDefaultAsync(t => t.TokenHash == hash, ct)
            ?? throw new UnauthorizedException("Your session has expired. Please log in again.");

        if (stored.RevokedAtUtc is not null)
        {
            // A rotated token was used again: treat it as stolen and end every session in this family.
            var family = await Db.RefreshTokens.Where(t => t.FamilyId == stored.FamilyId && t.RevokedAtUtc == null).ToListAsync(ct);
            foreach (var t in family) Revoke(t, "Reuse detected");
            await Db.SaveChangesAsync(ct);
            logger.LogWarning("Refresh token reuse detected for user {UserId}; family {FamilyId} revoked", stored.UserId, stored.FamilyId);
            throw new UnauthorizedException("Your session has expired. Please log in again.");
        }
        if (!stored.IsUsable(UtcNow) || stored.User.Status != AccountStatus.Active || !stored.User.IsActiveStatus)
            throw new UnauthorizedException("Your session has expired. Please log in again.");

        var response = await IssueTokensAsync(stored.User, stored.FamilyId, ct, save: false);
        Revoke(stored, "Rotated");
        stored.ReplacedByTokenHash = tokens.Hash(response.RefreshToken);
        await Db.SaveChangesAsync(ct);
        return response;
    }

    public async Task LogoutAsync(RefreshRequest request, CancellationToken ct)
    {
        var hash = tokens.Hash(request.RefreshToken);
        var stored = await Db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, ct);
        if (stored is null || stored.RevokedAtUtc is not null) return;
        if (CurrentUser.UserId is { } me && stored.UserId != me) throw new ForbiddenException();
        Revoke(stored, "Logged out");
        await Db.SaveChangesAsync(ct);
    }

    public async Task LogoutAllAsync(CancellationToken ct)
    {
        var userId = CurrentUser.RequireUserId();
        var user = await Db.Users.GetOrThrow(userId, ct);
        await RevokeAllAsync(userId, "Logged out everywhere", ct);
        user.SecurityStamp = Guid.NewGuid().ToString("N");
        await Db.SaveChangesAsync(ct);
    }

    public async Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken ct)
    {
        var user = await Db.Users.GetOrThrow(CurrentUser.RequireUserId(), ct);
        if (passwords.Verify(user, request.CurrentPassword) == PasswordCheck.Failed)
            throw RequestValidationException.For(nameof(request.CurrentPassword), "Your current password is incorrect.");
        user.PasswordHash = passwords.Hash(user, request.NewPassword);
        user.SecurityStamp = Guid.NewGuid().ToString("N");
        await RevokeAllAsync(user.Id, "Password changed", ct);
        await Db.SaveChangesAsync(ct);
    }

    public async Task ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken ct)
    {
        // Same response whether or not the email exists, so accounts can't be discovered.
        var normalized = Normalize(request.Email);
        var user = await Db.Users.FirstOrDefaultAsync(u => u.NormalizedEmail == normalized && u.Status == AccountStatus.Active, ct);
        if (user is null) return;
        var token = AddUserToken(user, TokenPurpose.PasswordReset, ResetTokenLifetime);
        await Db.SaveChangesAsync(ct);
        await email.SendAsync(user.Email, "Reset your VELORA password",
            $"Reset your password within 1 hour: {urls.Value.Link($"/auth/reset-password?email={Uri.EscapeDataString(user.Email)}&token={Uri.EscapeDataString(token)}")}\n" +
            $"Or use this code: {token}\nIf you didn't ask for this, you can ignore this email.", ct);
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct)
    {
        var normalized = Normalize(request.Email);
        var user = await Db.Users.FirstOrDefaultAsync(u => u.NormalizedEmail == normalized, ct);
        var stored = user is null ? null : await FindValidTokenAsync(user.Id, TokenPurpose.PasswordReset, request.Token, ct);
        if (user is null || stored is null) throw RequestValidationException.For(nameof(request.Token), "This reset link is invalid or has expired.");

        stored.UsedAtUtc = UtcNow;
        user.PasswordHash = passwords.Hash(user, request.NewPassword);
        user.SecurityStamp = Guid.NewGuid().ToString("N");
        user.FailedLoginCount = 0;
        user.LockoutEndUtc = null;
        await RevokeAllAsync(user.Id, "Password reset", ct);
        await Db.SaveChangesAsync(ct);
    }

    public async Task ConfirmEmailAsync(ConfirmEmailRequest request, CancellationToken ct)
    {
        var user = await Db.Users.GetOrThrow(request.UserId, ct);
        if (user.EmailConfirmed) return;
        var stored = await FindValidTokenAsync(user.Id, TokenPurpose.EmailConfirmation, request.Token, ct)
            ?? throw RequestValidationException.For(nameof(request.Token), "This confirmation link is invalid or has expired.");
        stored.UsedAtUtc = UtcNow;
        user.EmailConfirmed = true;
        await Db.SaveChangesAsync(ct);
    }

    public async Task ResendConfirmationAsync(CancellationToken ct)
    {
        var user = await Db.Users.GetOrThrow(CurrentUser.RequireUserId(), ct);
        if (user.EmailConfirmed) return;
        var token = AddUserToken(user, TokenPurpose.EmailConfirmation, ConfirmTokenLifetime);
        await Db.SaveChangesAsync(ct);
        await SendConfirmationAsync(user, token, ct);
    }

    public async Task<AuthUserDto> MeAsync(CancellationToken ct)
    {
        var user = await Db.Users.Include(u => u.UserRoles).ThenInclude(r => r.Role).GetOrThrow(CurrentUser.RequireUserId(), ct);
        return await ToDtoAsync(user, ct);
    }

    // ---------- helpers ----------

    private async Task<AuthResponse> IssueTokensAsync(User user, Guid familyId, CancellationToken ct, bool save = true)
    {
        var roles = await Db.UserRoles.Where(r => r.UserId == user.Id).Select(r => r.Role.Name).ToListAsync(ct);
        if (roles.Count == 0) roles = user.UserRoles.Select(r => r.Role?.Name).OfType<string>().ToList();
        var access = tokens.CreateAccessToken(user, roles);
        var refresh = tokens.CreateRandomToken();
        var refreshExpires = UtcNow.Add(tokens.RefreshTokenLifetime);
        Db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = tokens.Hash(refresh),
            FamilyId = familyId,
            ExpiresAtUtc = refreshExpires,
            CreatedByIp = CurrentUser.IpAddress,
            UserAgent = Truncate(CurrentUser.UserAgent, 512),
        });
        if (save) await Db.SaveChangesAsync(ct);
        var vendorId = await Db.Vendors.Where(v => v.OwnerUserId == user.Id).Select(v => (Guid?)v.Id).FirstOrDefaultAsync(ct);
        return new AuthResponse(access.Token, access.ExpiresAtUtc, refresh, refreshExpires,
            new AuthUserDto(user.Id, user.Name, user.Email, roles, user.AvatarUrl, user.EmailConfirmed, vendorId));
    }

    private async Task<AuthUserDto> ToDtoAsync(User user, CancellationToken ct)
    {
        var vendorId = await Db.Vendors.Where(v => v.OwnerUserId == user.Id).Select(v => (Guid?)v.Id).FirstOrDefaultAsync(ct);
        return new AuthUserDto(user.Id, user.Name, user.Email, user.UserRoles.Select(r => r.Role.Name).ToList(), user.AvatarUrl, user.EmailConfirmed, vendorId);
    }

    private string AddUserToken(User user, TokenPurpose purpose, TimeSpan lifetime)
    {
        var raw = tokens.CreateRandomToken();
        Db.UserTokens.Add(new UserToken { UserId = user.Id, Purpose = purpose, TokenHash = tokens.Hash(raw), ExpiresAtUtc = UtcNow.Add(lifetime) });
        return raw;
    }

    private async Task<UserToken?> FindValidTokenAsync(Guid userId, TokenPurpose purpose, string raw, CancellationToken ct)
    {
        var hash = tokens.Hash(raw);
        var now = UtcNow;
        return await Db.UserTokens.FirstOrDefaultAsync(t => t.UserId == userId && t.Purpose == purpose && t.TokenHash == hash && t.UsedAtUtc == null && t.ExpiresAtUtc > now, ct);
    }

    private Task SendConfirmationAsync(User user, string token, CancellationToken ct) =>
        email.SendAsync(user.Email, "Confirm your VELORA email", $"Welcome {user.Name}! Confirm your email: {urls.Value.Link($"/auth/confirm-email?userId={user.Id}&token={Uri.EscapeDataString(token)}")}\nCode: {token} (user {user.Id}).", ct);

    private async Task RevokeAllAsync(Guid userId, string reason, CancellationToken ct)
    {
        var active = await Db.RefreshTokens.Where(t => t.UserId == userId && t.RevokedAtUtc == null).ToListAsync(ct);
        foreach (var t in active) Revoke(t, reason);
    }

    private void Revoke(RefreshToken token, string reason)
    {
        token.RevokedAtUtc = UtcNow;
        token.RevokedByIp = CurrentUser.IpAddress;
        token.RevokeReason = reason;
    }

    private async Task RecordLoginAsync(Guid? userId, string email, bool success, string? reason, CancellationToken ct)
    {
        Db.LoginHistory.Add(NewLoginRow(userId, email, success, reason));
        await Db.SaveChangesAsync(ct);
    }

    private LoginHistory NewLoginRow(Guid? userId, string email, bool success, string? reason) => new()
    {
        UserId = userId,
        Email = Truncate(email, 256)!,
        IsSuccess = success,
        FailureReason = reason,
        IpAddress = CurrentUser.IpAddress,
        UserAgent = Truncate(CurrentUser.UserAgent, 512),
        CreatedAtUtc = UtcNow,
    };

    private async Task<string> NewReferralCodeAsync(string name, CancellationToken ct)
    {
        var stem = new string(name.Where(char.IsLetter).Take(5).ToArray()).ToUpperInvariant().PadRight(3, 'X');
        for (var i = 0; i < 10; i++)
        {
            var code = $"VEL-{stem}{Random.Shared.Next(10, 99)}";
            if (!await Db.Users.IgnoreQueryFilters().AnyAsync(u => u.ReferralCode == code, ct)) return code;
        }
        return $"VEL-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
    }

    public static string Normalize(string email) => email.Trim().ToUpperInvariant();
    private static string? Truncate(string? value, int max) => value is null ? null : value.Length <= max ? value : value[..max];
}

internal static class UserQueryExtensions
{
    public static async Task<User> GetOrThrow(this IQueryable<User> users, Guid id, CancellationToken ct) =>
        await users.FirstOrDefaultAsync(u => u.Id == id, ct) ?? throw new NotFoundException("User", id);
}
