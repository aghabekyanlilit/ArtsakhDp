using ArtsakhApp.Application._Common.Constants;
using FluentValidation;

namespace ArtsakhApp.Application.Identity.Auth.Models.Commands;

public class ResetPasswordCommandValidator : AbstractValidator<ResetPasswordCommand>
{
    public ResetPasswordCommandValidator()
    {
        RuleFor(x => x.NewPassword)
                 .NotNull()
                 .WithMessage(ValidationMessage.Required)
                 .NotEmpty()
                 .WithMessage(ValidationMessage.Required)
                 .Matches(ValidationPattern.Password)
                 .WithMessage(ValidationMessage.InvalidPasswordFormat);
    }
}
