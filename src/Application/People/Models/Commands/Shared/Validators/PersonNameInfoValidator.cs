using ArtsakhApp.Application._Common.Constants;

namespace ArtsakhApp.Application.People.Models.Commands.Shared.Validators;
public class PersonNameInfoValidator : AbstractValidator<PersonNameInfo>
{
    private const int MaxLengthValue = 50;

    public PersonNameInfoValidator()
    {
        RuleFor(x => x.Language)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .IsInEnum().WithMessage(ValidationMessage.InvalidEnum);

        RuleFor(x => x.FirstName)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .MaximumLength(MaxLengthValue).WithMessage($"{ValidationMessage.MaxLengthPrefix}{MaxLengthValue}")
            .Matches(ValidationPattern.NamePattern).WithMessage(ValidationMessage.InvalidNameCharacters);

        RuleFor(x => x.LastName)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .MaximumLength(MaxLengthValue).WithMessage($"{ValidationMessage.MaxLengthPrefix}{MaxLengthValue}")
            .Matches(ValidationPattern.NamePattern).WithMessage(ValidationMessage.InvalidNameCharacters);

        RuleFor(x => x.MiddleName)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .MaximumLength(MaxLengthValue).WithMessage($"{ValidationMessage.MaxLengthPrefix}{MaxLengthValue}")
            .Matches(ValidationPattern.NamePattern).WithMessage(ValidationMessage.InvalidNameCharacters);
    }
}
