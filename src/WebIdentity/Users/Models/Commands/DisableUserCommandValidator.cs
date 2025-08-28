using ArtsakhApp.Application._Common.Constants;
using FluentValidation;

namespace ArtsakhApp.WebIdentity.Users.Models.Commands;

public class DisableUserCommandValidator : AbstractValidator<DisableUserCommand>
{
    public DisableUserCommandValidator()
    {
        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage(ValidationMessage.Required)
            .Must(reason => !string.IsNullOrWhiteSpace(reason))
            .WithMessage("Reason cannot contain only spaces.");
    }
}
