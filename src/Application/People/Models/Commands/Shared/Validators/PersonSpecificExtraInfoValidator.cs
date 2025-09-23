using ArtsakhApp.Application._Common.Constants;

namespace ArtsakhApp.Application.People.Models.Commands.Shared.Validators;
public class PersonSpecificExtraInfoValidator : AbstractValidator<PersonSpecificExtraInfo>
{
    public PersonSpecificExtraInfoValidator()
    {
        RuleFor(x => x.ReturnToHomelandComment)
            .MaximumLength(500).WithMessage($"{ValidationMessage.MaxLengthPrefix}500");

        RuleFor(x => x.FinancialAssistanceNeedComment)
            .MaximumLength(500).WithMessage($"{ValidationMessage.MaxLengthPrefix}500");

        RuleFor(x => x.FinancialAssistanceOfferComment)
            .MaximumLength(500).WithMessage($"{ValidationMessage.MaxLengthPrefix}500");
    }
}
