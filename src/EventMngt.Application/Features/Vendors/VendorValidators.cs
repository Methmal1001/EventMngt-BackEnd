using FluentValidation;

namespace EventMngt.Application.Features.Vendors;

public sealed class SaveVendorRequestValidator : AbstractValidator<SaveVendorRequest>
{
    public SaveVendorRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MinimumLength(2).MaximumLength(120);
        RuleFor(x => x.Tagline).MaximumLength(160);
        RuleFor(x => x.Description).MaximumLength(5000);
        RuleFor(x => x.ServiceTypeId).NotEmpty();
        // Empty is allowed so a new vendor can sign up first; the profile checklist (Missing) asks for event types.
        RuleFor(x => x.CategoryIds).NotNull().Must(c => c.Count <= 20).WithMessage("Choose up to 20 event types.");
        RuleFor(x => x.Specialities).Must(s => s is null || s.Count <= 20);
        RuleForEach(x => x.Specialities).MaximumLength(80);
        RuleFor(x => x.District).NotEmpty().MaximumLength(60);
        RuleFor(x => x.Address).MaximumLength(300);
        RuleFor(x => x.Phone).Matches(@"^\+?[\d\s-]{9,15}$").When(x => !string.IsNullOrWhiteSpace(x.Phone));
        RuleFor(x => x.Email).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.Website).MaximumLength(300).Must(BeUrl).When(x => !string.IsNullOrWhiteSpace(x.Website)).WithMessage("Enter a full web address (https://…).");
        RuleFor(x => x.InstagramUrl).MaximumLength(300).Must(BeUrl).When(x => !string.IsNullOrWhiteSpace(x.InstagramUrl));
        RuleFor(x => x.FacebookUrl).MaximumLength(300).Must(BeUrl).When(x => !string.IsNullOrWhiteSpace(x.FacebookUrl));
        RuleFor(x => x.YoutubeUrl).MaximumLength(300).Must(BeUrl).When(x => !string.IsNullOrWhiteSpace(x.YoutubeUrl));
        RuleFor(x => x.YearsExperience).InclusiveBetween(0, 80);
        RuleFor(x => x.RegistrationNo).MaximumLength(60);
        RuleFor(x => x.OpeningHours).MaximumLength(200);
        RuleFor(x => x.ServiceAreas).Must(s => s is null || s.Count <= 30);
        RuleFor(x => x.ResponseHours).InclusiveBetween(1, 168);
    }

    private static bool BeUrl(string? url) => Uri.TryCreate(url, UriKind.Absolute, out var u) && (u.Scheme == Uri.UriSchemeHttps || u.Scheme == Uri.UriSchemeHttp);
}

public sealed class AddMediaRequestValidator : AbstractValidator<AddMediaRequest>
{
    public AddMediaRequestValidator()
    {
        RuleFor(x => x.MediaType).IsInEnum();
        RuleFor(x => x.Url).NotEmpty().MaximumLength(1000);
        RuleFor(x => x.ThumbnailUrl).MaximumLength(1000);
        RuleFor(x => x.Title).MaximumLength(150);
        RuleFor(x => x.DurationSeconds).InclusiveBetween(1, VendorService.MaxVideoSeconds).When(x => x.MediaType == Domain.Enums.MediaType.Video)
            .WithMessage($"Videos can be up to {VendorService.MaxVideoSeconds} seconds.");
    }
}

public sealed class SaveVendorFaqsRequestValidator : AbstractValidator<SaveVendorFaqsRequest>
{
    public SaveVendorFaqsRequestValidator()
    {
        RuleFor(x => x.Faqs).NotNull().Must(f => f.Count <= 30);
        RuleForEach(x => x.Faqs).ChildRules(f =>
        {
            f.RuleFor(x => x.Question).NotEmpty().MaximumLength(300);
            f.RuleFor(x => x.Answer).NotEmpty().MaximumLength(2000);
        });
    }
}

public sealed class SetUnavailableDatesRequestValidator : AbstractValidator<SetUnavailableDatesRequest>
{
    public SetUnavailableDatesRequestValidator() => RuleFor(x => x.Dates).NotNull().Must(d => d.Count <= 366);
}

public sealed class VerificationDecisionRequestValidator : AbstractValidator<VerificationDecisionRequest>
{
    public VerificationDecisionRequestValidator()
    {
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.Note).NotEmpty().When(x => x.Status == Domain.Enums.VerificationStatus.Rejected).WithMessage("Tell the vendor why.").MaximumLength(1000);
    }
}

public sealed class SetVendorStatusRequestValidator : AbstractValidator<SetVendorStatusRequest>
{
    public SetVendorStatusRequestValidator()
    {
        RuleFor(x => x.Status).IsInEnum()
            .NotEqual(Domain.Enums.AccountStatus.PendingPayment).WithMessage("A profile only waits for payment after choosing a paid plan; approve or reject its payment proof instead.");
        RuleFor(x => x.Reason).NotEmpty().When(x => x.Status != Domain.Enums.AccountStatus.Active).MaximumLength(500);
    }
}

public sealed class ReorderMediaRequestValidator : AbstractValidator<ReorderMediaRequest>
{
    public ReorderMediaRequestValidator() => RuleFor(x => x.MediaIds).NotNull().Must(m => m.Count <= 100);
}
