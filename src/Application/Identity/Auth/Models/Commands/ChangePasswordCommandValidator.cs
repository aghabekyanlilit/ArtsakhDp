using ArtsakhApp.Application._Common.Constants;
using FluentValidation;

namespace ArtsakhApp.Application.Identity.Auth.Models.Commands;

public class ChangePasswordCommandValidator : AbstractValidator<ChangePasswordCommand>
{
    public ChangePasswordCommandValidator()
    {
        RuleFor(x => x.NewPassword)
                 .NotNull()
                 .WithMessage(ValidationMessage.Required)
                 .NotEmpty()
                 .WithMessage(ValidationMessage.Required)
                 .Matches(ValidationPattern.Password)
                 .WithMessage(ValidationMessage.InvalidPasswordFormat);

        RuleFor(x => x.ConfirmPassword)
            .Equal(x => x.NewPassword)
            .WithMessage(ValidationMessage.PasswordsDoNotMatch);
    }
}
