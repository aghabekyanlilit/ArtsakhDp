using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Notifications.Models.Commands;

public class CreateNotificationByFilterCommandValidator : AbstractValidator<CreateNotificationByFilterCommand>
{
    public CreateNotificationByFilterCommandValidator()
    {
        RuleFor(x => x.Title)
           .NotEmpty().WithMessage(ValidationMessage.NotEmpty);

        RuleFor(x => x.Body)
          .NotEmpty().WithMessage(ValidationMessage.NotEmpty);

        When(x => x.SendingTypes != null && x.SendingTypes.Any(), () =>
        {
            RuleForEach(x => x.SendingTypes)
                .Must(value => Enum.IsDefined(typeof(NotificationSendingType), value))
                .WithMessage((model, value) => $"Invalid sending type: {value}");
        });
    }
}
