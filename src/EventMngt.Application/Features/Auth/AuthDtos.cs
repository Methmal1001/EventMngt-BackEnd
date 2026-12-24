namespace EventMngt.Application.Features.Auth;

public sealed record RegisterRequest(string Name, string Email, string Password, string? PhoneNumber, string Role, string? ReferralCode);
public sealed record LoginRequest(string Email, string Password);
public sealed record RefreshRequest(string RefreshToken);
public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);
public sealed record ForgotPasswordRequest(string Email);
public sealed record ResetPasswordRequest(string Email, string Token, string NewPassword);
public sealed record ConfirmEmailRequest(Guid UserId, string Token);

public sealed record AuthUserDto(Guid Id, string Name, string Email, IReadOnlyList<string> Roles, string? AvatarUrl, bool EmailConfirmed, Guid? VendorId);

public sealed record AuthResponse(
    string AccessToken,
    DateTime AccessTokenExpiresAtUtc,
    string RefreshToken,
    DateTime RefreshTokenExpiresAtUtc,
    AuthUserDto User);
