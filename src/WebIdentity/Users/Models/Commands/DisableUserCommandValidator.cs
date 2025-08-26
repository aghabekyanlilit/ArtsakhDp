using FluentValidation;

namespace ArtsakhApp.WebIdentity.Users.Models.Commands;

public class DisableUserCommandValidator : AbstractValidator<DisableUserCommand>
{
    public DisableUserCommandValidator()
    {
        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("Reason is required.")
            .Must(reason => !string.IsNullOrWhiteSpace(reason))
            .WithMessage("Reason cannot contain only spaces.");
    }
}
