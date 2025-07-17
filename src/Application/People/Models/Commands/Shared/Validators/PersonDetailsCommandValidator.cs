using System.Text.RegularExpressions;
using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application.Addresses.Models.Commands;
using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People.Models.Commands.Shared.Validators;
public class PersonDetailsCommandValidator : AbstractValidator<PersonDetailsCommand>
{
    private readonly IApplicationDbContext _context;
    private const int MaxLengthValue = 50;
    private readonly ICurrentUserService _currentUserService;
    private readonly bool _isCreateMode;
    public PersonDetailsCommandValidator(IApplicationDbContext context, 
        ICurrentUserService currentUserService, bool isCreateMode = true)
    {
        _context = context;
        _currentUserService = currentUserService;
        _isCreateMode = isCreateMode;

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
            .Must(BeValidDate).WithMessage(ValidationMessage.InvalidDateFormat);

        RuleFor(x => x.Language)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .IsInEnum().WithMessage(ValidationMessage.InvalidEnum);

        if (_isCreateMode)
        {
            When(x => x.IsLocalCitizen, () =>
            {
                RuleFor(x => x.SocialCard)
                    .Cascade(CascadeMode.Stop)
                    .NotEmpty().WithMessage(ValidationMessage.SocialCardRequiredForLocal)
                    .Matches(ValidationPattern.SocialCard).WithMessage(ValidationMessage.InvalidSocialCard)
                    .MustAsync(BeUniqueSocialCard).WithMessage(ValidationMessage.SocialCardExists);
            });

            When(x => !x.IsLocalCitizen, () =>
            {
                RuleFor(x => x.SocialCard)
                    .MustAsync(BeEmptyOrSameSocialCard)
                    .WithMessage(ValidationMessage.SocialCardMustBeUnchangedOrEmptyForNonLocal);
            });
        }
        else
        {
            RuleFor(x => x.SocialCard)
                .Cascade(CascadeMode.Stop)
                .Must((x, value) =>
                {
                    return x.IsLocalCitizen
                        ? !string.IsNullOrWhiteSpace(value) && Regex.IsMatch(value, ValidationPattern.SocialCard)
                        : string.IsNullOrWhiteSpace(value);
                })
                .WithMessage(x => x.IsLocalCitizen
                    ? ValidationMessage.SocialCardRequiredForLocal
                    : ValidationMessage.SocialCardMustBeEmptyForNonLocal);
        }

        RuleFor(x => x.IdentityDocumentType)
            .IsInEnum().WithMessage(ValidationMessage.InvalidEnum);

        RuleFor(x => x.IdentityDocumentNumber)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .MaximumLength(50).WithMessage($"{ValidationMessage.MaxLengthPrefix}50");

        RuleFor(x => x.DocumentIssueDate)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .Must(BeValidDate).WithMessage(ValidationMessage.InvalidDateFormat);

        RuleFor(x => x.DocumentExpiryDate)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
                .When(x => x.IdentityDocumentType != IdentityDocumentType.BirthCertificate)
            .Must(BeValidDate).WithMessage(ValidationMessage.InvalidDateFormat)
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

    private bool BeValidDate(string date)
    {
        return DateTime.TryParse(date, out _);
    }

    private async Task<bool> BeUniqueSocialCard(string socialCard, CancellationToken cancellationToken)
    {
        return !await _context.People
            .AsNoTracking()
            .AnyAsync(p =>
                p.SocialCard == socialCard &&
                p.Id != _currentUserService.PersonId!.Value,
                cancellationToken);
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
