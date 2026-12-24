using EventMngt.Domain.Enums;
using FluentValidation;

namespace EventMngt.Application.Features.Listings;

public sealed class SaveListingRequestValidator : AbstractValidator<SaveListingRequest>
{
    public SaveListingRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MinimumLength(4).MaximumLength(150);
        RuleFor(x => x.ServiceTypeId).NotEmpty();
        RuleFor(x => x.CategoryIds).NotEmpty().Must(c => c.Count <= 20);
        RuleFor(x => x.Description).MaximumLength(5000);
        RuleFor(x => x.ImageUrl).MaximumLength(1000);
        RuleFor(x => x.Gallery).Must(g => g is null || g.Count <= 20).WithMessage("Up to 20 gallery images.");
        RuleFor(x => x.Packages).NotNull().Must(p => p.Count <= 4).WithMessage("Up to 4 packages.")
            .Must(p => p.Select(x => x.Tier).Distinct().Count() == p.Count).WithMessage("Each package tier can be used once.");
        RuleForEach(x => x.Packages).ChildRules(p =>
        {
            p.RuleFor(x => x.Tier).IsInEnum();
            p.RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
            p.RuleFor(x => x.Price).GreaterThan(0).LessThan(100_000_000);
            p.RuleFor(x => x.Description).MaximumLength(1000);
            p.RuleFor(x => x.Features).Must(f => f is null || f.Count <= 20);
        });
        RuleFor(x => x.DiscountPercent).InclusiveBetween(1, 90).When(x => x.DiscountPercent.HasValue);
        RuleFor(x => x.OfferEndsAtUtc).NotNull().When(x => x.DiscountPercent.HasValue).WithMessage("Set when the discount ends.");
    }
}

public sealed class ModerateListingRequestValidator : AbstractValidator<ModerateListingRequest>
{
    public ModerateListingRequestValidator()
    {
        RuleFor(x => x.Decision).Must(d => d is ModerationAction.Approved or ModerationAction.Rejected or ModerationAction.ChangesRequested or ModerationAction.Unpublished)
            .WithMessage("Decision must be approved, rejected, changes_requested or unpublished.");
        RuleFor(x => x.Note).NotEmpty().When(x => x.Decision is ModerationAction.Rejected or ModerationAction.ChangesRequested).WithMessage("Tell the vendor what to change.").MaximumLength(1000);
        RuleFor(x => x.AdminNotes).MaximumLength(2000);
    }
}
