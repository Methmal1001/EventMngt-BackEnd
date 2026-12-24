using FluentValidation;

namespace EventMngt.Application.Features.Gamification;

public sealed class UpdatePointRuleRequestValidator : AbstractValidator<UpdatePointRuleRequest>
{
    public UpdatePointRuleRequestValidator()
    {
        RuleFor(x => x.Label).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Points).InclusiveBetween(0, 1000);
        RuleFor(x => x.DailyCap).InclusiveBetween(0, 100);
    }
}

public sealed class SaveRewardRequestValidator : AbstractValidator<SaveRewardRequest>
{
    public SaveRewardRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Description).MaximumLength(500);
        RuleFor(x => x.Cost).InclusiveBetween(1, 100000);
        RuleFor(x => x.Stock).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Value).MaximumLength(120);
    }
}
