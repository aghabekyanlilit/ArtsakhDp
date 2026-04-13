using ArtsakhApp.Application._Common.Constants;
using FluentValidation;

namespace ArtsakhApp.Application.ContactVerificationRequest.Models.Commands;

public class RequestEmailChangeVerificationCommandValidator : AbstractValidator<RequestEmailChangeVerificationCommand>
{
    public RequestEmailChangeVerificationCommandValidator()
    {
        RuleFor(x => x.NewEmail)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(ValidationMessage.Required)
            .MaximumLength(254).WithMessage(ValidationMessage.EmailInvalidLength)
            .Matches(ValidationPattern.Email)
            .WithMessage(ValidationMessage.InvalidEmailFormat);
    }
}
