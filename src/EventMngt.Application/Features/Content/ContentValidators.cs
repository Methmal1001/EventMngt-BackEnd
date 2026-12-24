using FluentValidation;

namespace EventMngt.Application.Features.Content;

public sealed class SaveFaqRequestValidator : AbstractValidator<SaveFaqRequest>
{
    public SaveFaqRequestValidator()
    {
        RuleFor(x => x.Question).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Answer).NotEmpty().MaximumLength(4000);
        RuleFor(x => x.GroupName).NotEmpty().MaximumLength(60);
    }
}

public sealed class UpdateSettingRequestValidator : AbstractValidator<UpdateSettingRequest>
{
    public UpdateSettingRequestValidator() => RuleFor(x => x.Value).MaximumLength(4000);
}

public sealed class CreateEnquiryRequestValidator : AbstractValidator<CreateEnquiryRequest>
{
    public CreateEnquiryRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Phone).MaximumLength(20);
        RuleFor(x => x.Subject).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Message).NotEmpty().MinimumLength(10).MaximumLength(4000);
    }
}

public sealed class UpdateEnquiryRequestValidator : AbstractValidator<UpdateEnquiryRequest>
{
    public UpdateEnquiryRequestValidator()
    {
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.ReplyNote).MaximumLength(4000);
    }
}
