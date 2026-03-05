using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application.TimeProvider;
using FluentValidation;

namespace ArtsakhApp.Application.Notifications.Models.Commands;

public class CreateTechnicalNotificationCommandValidator : AbstractValidator<CreateTechnicalNotificationCommand>
{
    public CreateTechnicalNotificationCommandValidator(IDateTime dateTime)
    {
        RuleFor(x => x.TargetUserType)
            .IsInEnum().WithMessage(ValidationMessage.InvalidEnum);

        RuleFor(x => x.StartDate)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty);

        RuleFor(x => x.EndDate)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .GreaterThan(x => x.StartDate).WithMessage("EndDate must be greater than StartDate")
            .NotEqual(x => x.StartDate).WithMessage("StartDate and EndDate cannot be equal")
            .Must((cmd, endDate) => !endDate.HasValue || endDate.Value.Date >= dateTime.Now.Date).WithMessage("EndDate must not be earlier than the current date");

        RuleFor(x => x.Translations)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .Must(t => t == null || t.Select(x => x.Language).Distinct().Count() == t.Count)
            .WithMessage(ValidationMessage.ShouldBeUnique);

        RuleForEach(x => x.Translations).ChildRules(translation =>
        {
            translation.RuleFor(x => x.Language)
                .IsInEnum().WithMessage(ValidationMessage.InvalidEnum);

            translation.RuleFor(x => x.Title)
                .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
                .Must(x => !string.IsNullOrWhiteSpace(x)).WithMessage(ValidationMessage.CannotBeWhitespace);

            translation.RuleFor(x => x.Body)
                .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
                .Must(x => !string.IsNullOrWhiteSpace(x)).WithMessage(ValidationMessage.CannotBeWhitespace);
        });
    }
}
