using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application.Addresses.Models.Commands;
using ArtsakhApp.Application.DbContexts;

namespace ArtsakhApp.Application.People.Models.Commands;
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
            .Must(BeValidDate).WithMessage(ValidationMessage.InvalidDateFormat);

        RuleFor(x => x.DocumentExpiryDate)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .Must(BeValidDate).WithMessage(ValidationMessage.InvalidDateFormat);

        RuleFor(x => x.DocumentIssuer)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .MaximumLength(100).WithMessage($"{ValidationMessage.MaxLengthPrefix}100");

        RuleFor(x => x.Gender)
            .IsInEnum().WithMessage(ValidationMessage.InvalidEnum);

        When(x => x.AddressMatches, () =>
        {
            RuleFor(x => x.RegistrationAddress)
                .Must(addr =>
                    addr == null ||
                    (
                        addr.RepublicId == null &&
                        addr.ProvinceId == null &&
                        addr.CommunityId == null &&
                        string.IsNullOrWhiteSpace(addr.StreetAndNumber)
                    ))
                .WithMessage("Registration address must be empty if AddressMatches is true.");
        });

        When(x => !x.AddressMatches, () =>
        {
            RuleFor(x => x.RegistrationAddress)
                .NotNull().WithMessage("Registration address is required when addresses do not match.")
                .SetValidator(new UpsertAddressCommandValidator(_context));
        });

        RuleFor(x => x.ResidentialAddress)
            .NotNull().WithMessage(ValidationMessage.NotEmpty)
            .SetValidator(new UpsertAddressCommandValidator(_context));

        RuleFor(x => x.Birthplace)
            .NotNull().WithMessage(ValidationMessage.NotEmpty)
            .SetValidator(new UpsertAddressCommandValidator(_context));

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

    private bool BeValidDate(string date)
    {
        return DateTime.TryParse(date, out _);
    }
}
