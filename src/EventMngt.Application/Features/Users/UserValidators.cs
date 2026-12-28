using EventMngt.Domain.Common;
using FluentValidation;

namespace EventMngt.Application.Features.Users;

public sealed class UpdateProfileRequestValidator : AbstractValidator<UpdateProfileRequest>
{
    public UpdateProfileRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MinimumLength(2).MaximumLength(100);
        RuleFor(x => x.PhoneNumber).Matches(@"^\+?[\d\s-]{9,15}$").When(x => !string.IsNullOrWhiteSpace(x.PhoneNumber)).WithMessage("Enter a valid phone number, e.g. +94 77 123 4567.");
        RuleFor(x => x.AvatarUrl).MaximumLength(1000);
        RuleFor(x => x.Location).MaximumLength(100);
        RuleFor(x => x.Bio).MaximumLength(300);
        RuleFor(x => x.Interests).Must(i => i is null || i.Count <= 20).WithMessage("Choose up to 20 interests.");
        RuleForEach(x => x.Interests).MaximumLength(60);
        RuleFor(x => x.PreferredCategoryIds).Must(i => i is null || i.Count <= 30);
    }
}

public sealed class UpdatePreferencesRequestValidator : AbstractValidator<UpdatePreferencesRequest>
{
    public UpdatePreferencesRequestValidator()
    {
        RuleFor(x => x.NotificationPreferences).NotNull();
        RuleFor(x => x.PrivacyPreferences).NotNull();
    }
}

public sealed class CloseAccountRequestValidator : AbstractValidator<CloseAccountRequest>
{
    public CloseAccountRequestValidator()
    {
        RuleFor(x => x.Password).NotEmpty();
        RuleFor(x => x.Confirm).Must(c => string.Equals(c?.Trim(), "DELETE", StringComparison.OrdinalIgnoreCase)).WithMessage("Type DELETE to confirm.");
    }
}

public sealed class SetUserStatusRequestValidator : AbstractValidator<SetUserStatusRequest>
{
    public SetUserStatusRequestValidator()
    {
        RuleFor(x => x.Status).IsInEnum().NotEqual(Domain.Enums.AccountStatus.PendingPayment).WithMessage("Pending payment applies to business profiles only.");
        RuleFor(x => x.Reason).NotEmpty().When(x => x.Status != Domain.Enums.AccountStatus.Active).WithMessage("Give a reason.").MaximumLength(500);
    }
}

public sealed class SetUserRolesRequestValidator : AbstractValidator<SetUserRolesRequest>
{
    public SetUserRolesRequestValidator()
    {
        RuleFor(x => x.Roles).NotEmpty();
        RuleForEach(x => x.Roles).Must(r => RoleNames.All.Contains(r)).WithMessage($"Role must be one of: {string.Join(", ", RoleNames.All)}.");
    }
}
