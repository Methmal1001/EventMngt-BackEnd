using FluentValidation;

namespace EventMngt.Application.Features.Bookings;

public sealed class CreateBookingRequestValidator : AbstractValidator<CreateBookingRequest>
{
    public CreateBookingRequestValidator()
    {
        RuleFor(x => x.VendorId).NotEmpty();
        RuleFor(x => x.CategoryId).NotEmpty();
        RuleFor(x => x.Tier).IsInEnum().When(x => x.Tier.HasValue);
        RuleFor(x => x.EventDate).GreaterThanOrEqualTo(_ => DateOnly.FromDateTime(DateTime.UtcNow)).WithMessage("Choose a date in the future.")
            .LessThanOrEqualTo(_ => DateOnly.FromDateTime(DateTime.UtcNow.AddYears(3))).WithMessage("Choose a date within the next 3 years.");
        RuleFor(x => x.Location).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Guests).InclusiveBetween(1, 100_000);
        RuleFor(x => x.Requirements).MaximumLength(3000);
    }
}

public sealed class SendQuoteRequestValidator : AbstractValidator<SendQuoteRequest>
{
    public SendQuoteRequestValidator()
    {
        RuleFor(x => x.Amount).GreaterThan(0).LessThan(1_000_000_000);
        RuleFor(x => x.Message).MaximumLength(3000);
        RuleFor(x => x.ValidUntil).GreaterThanOrEqualTo(_ => DateOnly.FromDateTime(DateTime.UtcNow)).WithMessage("The quote must be valid until a future date.");
    }
}

public sealed class ReasonRequestValidator : AbstractValidator<ReasonRequest>
{
    public ReasonRequestValidator() => RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
}
