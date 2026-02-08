using ArtsakhApp.Application._Common.Constants;

namespace ArtsakhApp.Application.Conversations.Models.Commands;

public class SendMessageCommandValidator : AbstractValidator<SendMessageCommand>
{
    public SendMessageCommandValidator()
    {
        RuleFor(x => x.Body)
            .NotEmpty()
            .WithMessage(ValidationMessage.NotEmpty)
            .Must(body => !string.IsNullOrWhiteSpace(body))
            .WithMessage(ValidationMessage.NotNull);
    }
}
