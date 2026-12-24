using FluentValidation;

namespace EventMngt.Application.Features.Reviews;

public sealed class CreateReviewRequestValidator : AbstractValidator<CreateReviewRequest>
{
    public CreateReviewRequestValidator()
    {
        RuleFor(x => x.BookingId).NotEmpty();
        RuleFor(x => x.Quality).InclusiveBetween(1, 5);
        RuleFor(x => x.Communication).InclusiveBetween(1, 5);
        RuleFor(x => x.Value).InclusiveBetween(1, 5);
        RuleFor(x => x.Professionalism).InclusiveBetween(1, 5);
        RuleFor(x => x.Title).NotEmpty().MinimumLength(4).MaximumLength(120);
        RuleFor(x => x.Body).NotEmpty().MinimumLength(30).WithMessage("Write at least 30 characters so others can learn from your experience.").MaximumLength(4000);
        RuleFor(x => x.Photos).Must(p => p is null || p.Count <= 6).WithMessage("Up to 6 photos.");
    }
}

public sealed class ReportReviewRequestValidator : AbstractValidator<ReportReviewRequest>
{
    public ReportReviewRequestValidator() => RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
}

public sealed class ReplyReviewRequestValidator : AbstractValidator<ReplyReviewRequest>
{
    public ReplyReviewRequestValidator() => RuleFor(x => x.Body).NotEmpty().MinimumLength(5).MaximumLength(2000);
}

public sealed class ModerateReviewRequestValidator : AbstractValidator<ModerateReviewRequest>
{
    public ModerateReviewRequestValidator()
    {
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.Note).MaximumLength(500);
    }
}
