using EventMngt.Application.Common.Models;
using EventMngt.Domain.Enums;

namespace EventMngt.Application.Features.Users;

public sealed record NotificationPrefsDto(bool Email, bool Sms, bool Push, bool Offers, bool Reminders);
public sealed record PrivacyPrefsDto(bool PublicProfile, bool ShowReviewName, bool ShareActivity);

public sealed record ProfileDto(
    Guid Id, string Name, string Email, string? PhoneNumber, string? AvatarUrl, string? Location, string? Bio,
    IReadOnlyList<string> Interests, IReadOnlyList<Guid> PreferredCategoryIds, IReadOnlyList<string> Roles,
    bool EmailConfirmed, string ReferralCode, NotificationPrefsDto NotificationPreferences, PrivacyPrefsDto PrivacyPreferences,
    int CompletenessPercent, IReadOnlyList<string> Missing, DateTime CreatedAtUtc);

public sealed record UpdateProfileRequest(string Name, string? PhoneNumber, string? AvatarUrl, string? Location, string? Bio, List<string>? Interests, List<Guid>? PreferredCategoryIds);
public sealed record UpdatePreferencesRequest(NotificationPrefsDto NotificationPreferences, PrivacyPrefsDto PrivacyPreferences);
public sealed record CloseAccountRequest(string Password, string Confirm);

public sealed record AdminUserDto(Guid Id, string Name, string Email, string? PhoneNumber, IReadOnlyList<string> Roles, AccountStatus Status,
    bool EmailConfirmed, DateTime? LastLoginAtUtc, DateTime? LockoutEndUtc, bool IsActiveStatus, DateTime CreatedAtUtc);
public sealed record SetUserStatusRequest(AccountStatus Status, string? Reason);
public sealed record SetUserRolesRequest(List<string> Roles);

public sealed class UserQuery : PageQuery
{
    public string? Role { get; set; }
    public AccountStatus? Status { get; set; }
}
