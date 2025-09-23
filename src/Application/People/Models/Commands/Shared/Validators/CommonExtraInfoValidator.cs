using ArtsakhApp.Application._Common.Constants;

namespace ArtsakhApp.Application.People.Models.Commands.Shared.Validators;
public class CommonExtraInfoValidator : AbstractValidator<CommonExtraInfo>
{
    public CommonExtraInfoValidator()
    {
        RuleFor(x => x.Education)
            .MaximumLength(100).WithMessage($"{ValidationMessage.MaxLengthPrefix}100");

        RuleFor(x => x.Degree)
            .MaximumLength(100).WithMessage($"{ValidationMessage.MaxLengthPrefix}100");

        RuleFor(x => x.Profession)
            .MaximumLength(100).WithMessage($"{ValidationMessage.MaxLengthPrefix}100");

        RuleFor(x => x.Occupation)
            .MaximumLength(100).WithMessage($"{ValidationMessage.MaxLengthPrefix}100");

        RuleFor(x => x.StudyInstitution)
            .MaximumLength(100).WithMessage($"{ValidationMessage.MaxLengthPrefix}100");

        RuleFor(x => x.HealthCondition)
            .MaximumLength(200).WithMessage($"{ValidationMessage.MaxLengthPrefix}200");

        RuleFor(x => x.DependentsCount)
            .GreaterThanOrEqualTo(0).WithMessage(ValidationMessage.MustBePositiveOrZero);
    }
}

