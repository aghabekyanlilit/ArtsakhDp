using System.Text.RegularExpressions;
using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application.Addresses.Models.Commands;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People.Models.Commands.Shared.Validators;
public class PersonDetailsCommandValidator : AbstractValidator<PersonDetailsCommand>
{
    private readonly IApplicationDbContext _context;
    private const int MaxLengthValue = 50;
    private readonly ICurrentUserService _currentUserService;
    private readonly Guid? _excludePersonId;
    private readonly bool _excludeCurrentUserIfNull;
    public PersonDetailsCommandValidator(IApplicationDbContext context, 
        ICurrentUserService currentUserService,
        Guid? excludePersonId = null,
        bool excludeCurrentUserIfNull = true)
    {
        _context = context;
        _currentUserService = currentUserService;
        _excludePersonId = excludePersonId;
        _excludeCurrentUserIfNull = excludeCurrentUserIfNull;

        var exclusionId = _excludePersonId;

        if (exclusionId == null && _excludeCurrentUserIfNull)
        {
            exclusionId = _currentUserService.PersonId;
        }

        RuleFor(x => x.Firstname)
          .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
           .MaximumLength(MaxLengthValue).WithMessage($"{ValidationMessage.MaxLengthPrefix}{MaxLengthValue}");

        RuleFor(x => x.Lastname)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .MaximumLength(MaxLengthValue).WithMessage($"{ValidationMessage.MaxLengthPrefix}{MaxLengthValue}");

        RuleFor(x => x.Middlename)
           .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
           .MaximumLength(MaxLengthValue).WithMessage($"{ValidationMessage.MaxLengthPrefix}{MaxLengthValue}");

        RuleFor(x => x.Birthdate)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .Must(BePastOrToday).WithMessage(ValidationMessage.InvalidDate);

        RuleFor(x => x.Language)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .IsInEnum().WithMessage(ValidationMessage.InvalidEnum);

        When(x => x.IsLocalCitizen, () =>
        {
            RuleFor(x => x.SocialCard)
                .Cascade(CascadeMode.Stop)
                .NotEmpty().WithMessage(ValidationMessage.SocialCardRequiredForLocal)
                .MustAsync((person, socialCard, cancellationToken) => BeUniqueSocialCard(socialCard, exclusionId, cancellationToken))
                .WithMessage(ValidationMessage.SocialCardExists);
        });

        When(x => !x.IsLocalCitizen, () =>
        {
            RuleFor(x => x.SocialCard)
                .MustAsync(BeEmptyOrSameSocialCard)
                .WithMessage(ValidationMessage.SocialCardMustBeUnchangedOrEmptyForNonLocal);
        });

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

    private async Task<bool> BeUniqueSocialCard(string socialCard, Guid? excludePersonId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(socialCard))
            return true;

        return !await _context.People
            .AsNoTracking()
            .AnyAsync(p => p.SocialCard == socialCard && (excludePersonId == null || p.Id != excludePersonId), cancellationToken);
    }

    private async Task<bool> BeEmptyOrSameSocialCard(PersonDetailsCommand command, string socialCard, CancellationToken cancellationToken)
    {
        var existingSocialCard = await _context.People
            .AsNoTracking()
            .Where(p => p.Id == _currentUserService.PersonId!.Value)
            .Select(p => p.SocialCard)
            .FirstOrDefaultAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(socialCard))
            return true;

        if (socialCard == existingSocialCard)
            return true;

        return false;
    }
}
