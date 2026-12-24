using FluentValidation;

namespace EventMngt.Application.Features.Planning;

public sealed class SaveCustomerEventRequestValidator : AbstractValidator<SaveCustomerEventRequest>
{
    public SaveCustomerEventRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.CategoryId).NotEmpty();
        RuleFor(x => x.Location).MaximumLength(150);
        RuleFor(x => x.Budget).GreaterThanOrEqualTo(0).LessThan(10_000_000_000);
        RuleFor(x => x.Description).MaximumLength(2000);
        RuleFor(x => x.GuestCount).InclusiveBetween(0, 100_000);
        RuleFor(x => x.Notes).MaximumLength(5000);
    }
}

public sealed class SaveTaskRequestValidator : AbstractValidator<SaveTaskRequest>
{
    public SaveTaskRequestValidator() => RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
}

public sealed class SaveGuestRequestValidator : AbstractValidator<SaveGuestRequest>
{
    public SaveGuestRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Phone).MaximumLength(20);
        RuleFor(x => x.GroupName).MaximumLength(60);
        RuleFor(x => x.Rsvp).IsInEnum();
    }
}

public sealed class SaveBudgetItemRequestValidator : AbstractValidator<SaveBudgetItemRequest>
{
    public SaveBudgetItemRequestValidator()
    {
        RuleFor(x => x.Label).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Estimated).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Actual).GreaterThanOrEqualTo(0);
    }
}
