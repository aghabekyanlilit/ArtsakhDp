using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Notifications.Models.Commands;

public class CreateNotificationForUserCommandValidator : AbstractValidator<CreateNotificationForUserCommand>
{
    public CreateNotificationForUserCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty()
            .WithMessage(ValidationMessage.NotEmpty)
            .NotNull()
            .WithMessage(ValidationMessage.Required);

        RuleFor(x => x.Title)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .NotNull()
            .WithMessage(ValidationMessage.Required);

        RuleFor(x => x.Body)
           .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
           .NotNull()
           .WithMessage(ValidationMessage.Required);

        When(x => x.SendingTypes != null && x.SendingTypes.Any(), () =>
        {
            RuleForEach(x => x.SendingTypes)
                .Must(value => Enum.IsDefined(typeof(NotificationSendingType), value))
                .WithMessage((model, value) => $"Invalid sending type: {value}");
        });
    }
}
