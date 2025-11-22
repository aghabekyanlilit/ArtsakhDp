using ArtsakhApp.Application._Common.Constants;

namespace ArtsakhApp.Application.Notifications.Models.Commands;

public class CreateNotificationByFilterCommandValidator : AbstractValidator<CreateNotificationByFilterCommand>
{
    public CreateNotificationByFilterCommandValidator()
    {
        RuleFor(x => x.Title)
           .NotEmpty().WithMessage(ValidationMessage.NotEmpty);

        RuleFor(x => x.Body)
          .NotEmpty().WithMessage(ValidationMessage.NotEmpty);

        RuleFor(x => x.SendingTypes)
            .IsInEnum().WithMessage(ValidationMessage.InvalidEnum);

        RuleFor(x => x.SendingTypes)
            .NotNull().WithMessage(ValidationMessage.NotNull)
            .Must(x => x.Any())
            .WithMessage(ValidationMessage.NotEmpty);

        RuleForEach(x => x.SendingTypes)
            .IsInEnum()
            .WithMessage(type => $"Invalid sending type: {type}");
    }
}
