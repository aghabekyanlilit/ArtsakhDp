using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application.People.Models.Commands.Create;

namespace ArtsakhApp.Application.People.Models.Commands.Shared.Validators;
public class PersonBasicCommandValidator : AbstractValidator<PersonBasicCommand>
{
    public PersonBasicCommandValidator()
    {
        RuleFor(x => x.Name)
             .NotNull().WithMessage(ValidationMessage.NotEmpty)
             .SetValidator(new PersonNameInfoValidator());

        RuleFor(x => x.Birthdate)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .Must(BeAValidDate).WithMessage(ValidationMessage.InvalidDate);
            //.Must(AgeHelper.IsAtLeastAge).WithMessage(ValidationMessage.InvalidMinimumAge);
    }

    private bool BeAValidDate(string birthdate)
    {
        return DateTime.TryParse(birthdate, out var dt) && dt <= DateTime.Today;
    }
}
