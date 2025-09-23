using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People.Models.Commands.Shared.Validators;
public class PersonIdentityInfoValidator : AbstractValidator<PersonIdentityInfo>
{
    public PersonIdentityInfoValidator()
    {
        RuleFor(x => x.IdentityDocumentType)
            .IsInEnum().WithMessage(ValidationMessage.InvalidEnum);

        RuleFor(x => x.IdentityDocumentNumber)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .MaximumLength(50).WithMessage($"{ValidationMessage.MaxLengthPrefix}50");

        RuleFor(x => x.DocumentIssueDate)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .Must(BePastOrToday).WithMessage(ValidationMessage.InvalidDate);

        RuleFor(x => x.DocumentExpiryDate)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
                .When(x => x.IdentityDocumentType != IdentityDocumentType.BirthCertificate)
            .Must(BeValidDateFormat).WithMessage(ValidationMessage.InvalidDate)
                .When(x => x.DocumentExpiryDate != null);

        RuleFor(x => x.DocumentIssuer)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
                .When(x => x.IdentityDocumentType != IdentityDocumentType.BirthCertificate)
            .MaximumLength(100).WithMessage($"{ValidationMessage.MaxLengthPrefix}100")
                .When(x => !string.IsNullOrWhiteSpace(x.DocumentIssuer));

        RuleFor(x => x.Gender)
            .IsInEnum().WithMessage(ValidationMessage.InvalidEnum);
    }

    private bool BePastOrToday(string date) =>
        DateTime.TryParse(date, out var parsedDate) && parsedDate <= DateTime.UtcNow.Date;

    private bool BeValidDateFormat(string date) =>
        DateTime.TryParse(date, out _);
}
