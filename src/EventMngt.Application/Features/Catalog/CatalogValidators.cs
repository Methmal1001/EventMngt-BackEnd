using FluentValidation;

namespace EventMngt.Application.Features.Catalog;

public sealed class SaveCategoryRequestValidator : AbstractValidator<SaveCategoryRequest>
{
    public SaveCategoryRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Slug).MaximumLength(120).Matches("^[a-z0-9-]+$").When(x => !string.IsNullOrEmpty(x.Slug)).WithMessage("Slug may only contain lowercase letters, numbers and dashes.");
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.ImageUrl).MaximumLength(1000);
    }
}

public sealed class SaveServiceTypeRequestValidator : AbstractValidator<SaveServiceTypeRequest>
{
    public SaveServiceTypeRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Slug).MaximumLength(120).Matches("^[a-z0-9-]+$").When(x => !string.IsNullOrEmpty(x.Slug));
        RuleFor(x => x.ShortDescription).MaximumLength(300);
        RuleFor(x => x.Description).MaximumLength(2000);
        RuleFor(x => x.StartingPrice).GreaterThanOrEqualTo(0);
        RuleForEach(x => x.Features).MaximumLength(120);
        RuleForEach(x => x.Specialities).MaximumLength(120);
    }
}
