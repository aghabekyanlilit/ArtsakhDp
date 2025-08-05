using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application.Addresses.Models.Commands;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People.Models.Commands.Shared.Validators;
public class PersonExtendedCommandValidator : AbstractValidator<PersonExtendedCommand>
{
    private readonly IApplicationDbContext _context;
    public PersonExtendedCommandValidator(IApplicationDbContext context)
    {
        _context = context;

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

        When(x => x.AddressMatches, () =>
        {
            RuleFor(x => x.RegistrationAddress)
                .Must(addr =>
                    addr == null ||
                    
                        addr.RepublicId == null &&
                        addr.ProvinceId == null &&
                        addr.CommunityId == null &&
                        string.IsNullOrWhiteSpace(addr.StreetAndNumber)
                    )
                .WithMessage("Registration address must be empty if AddressMatches is true.");
        });

        When(x => !x.AddressMatches, () =>
        {
            RuleFor(x => x.RegistrationAddress)
                .NotNull().WithMessage("Registration address is required when addresses do not match.")
                .DependentRules(() =>
                {
                    RuleFor(x => x.RegistrationAddress!)
                        .SetValidator(new UpsertAddressCommandValidator(_context));
                });
        });

        When(x => x.ResidentialAddress is not null, () =>
        {
            RuleFor(x => x.ResidentialAddress!)
                .SetValidator(new UpsertAddressCommandValidator(_context, isResidential: true));
        });

        When(x => x.Birthplace is not null, () =>
        {
            RuleFor(x => x.Birthplace!)
                .SetValidator(new UpsertAddressCommandValidator(_context));
        });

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

        RuleFor(x => x.ReturnToHomelandComment)
            .MaximumLength(500).WithMessage($"{ValidationMessage.MaxLengthPrefix}500");

        RuleFor(x => x.FinancialAssistanceNeedComment)
            .MaximumLength(500).WithMessage($"{ValidationMessage.MaxLengthPrefix}500");

        RuleFor(x => x.FinancialAssistanceOfferComment)
            .MaximumLength(500).WithMessage($"{ValidationMessage.MaxLengthPrefix}500");

        RuleFor(x => x.DependentsCount)
            .GreaterThanOrEqualTo(0).WithMessage(ValidationMessage.MustBePositiveOrZero);
    }

    private bool BePastOrToday(string date)
    {
        if (DateTime.TryParse(date, out var parsedDate))
        {
            return parsedDate <= DateTime.UtcNow.Date;
        }

        return false;
    }

    private bool BeValidDateFormat(string date)
    {
        return DateTime.TryParse(date, out _);
    }
}
