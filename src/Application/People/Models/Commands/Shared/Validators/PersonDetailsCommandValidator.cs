using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.People.Models.Commands.Update;

namespace ArtsakhApp.Application.People.Models.Commands.Shared.Validators;
public class PersonDetailsCommandValidator : AbstractValidator<PersonDetailsCommand>
{
    private readonly IApplicationDbContext _context;
    private readonly Guid? _excludePersonId;
    public PersonDetailsCommandValidator(
        IApplicationDbContext context, 
        Guid? excludePersonId = null)
    {
        _context = context;
        _excludePersonId = excludePersonId;

        RuleFor(x => x.Basic)
                .NotNull().WithMessage(ValidationMessage.NotEmpty)
                .SetValidator(new PersonBasicCommandValidator());

        When(x => x.Identity.IsLocalCitizen, () =>
        {
            RuleFor(x => x.Identity.SocialCard)
                .Cascade(CascadeMode.Stop)
                .NotEmpty().WithMessage(ValidationMessage.SocialCardRequiredForLocal)
                .Matches(ValidationPattern.SocialCard)
                .WithMessage(ValidationMessage.InvalidSocialCard)
                .MustAsync((person, socialCard, cancellationToken) => BeUniqueSocialCard(socialCard, _excludePersonId, cancellationToken))
                .WithMessage(ValidationMessage.SocialCardExists);
        });

        RuleFor(x => x.Identity.SocialCard)
            .MustAsync(async (command, socialCard, cancellationToken) =>
            {
                var person = await _context.People
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => p.Id == _excludePersonId, cancellationToken);

                if (person == null)
                    return true;

                if (!string.Equals(person.SocialCard, socialCard, StringComparison.OrdinalIgnoreCase) ||
                    person.IsLocalCitizen != command.Identity.IsLocalCitizen)
                {
                    bool hasLinkedData = await _context.PersonRelationships
                        .AnyAsync(r => r.ToPersonId == person.Id || r.FromPersonId == person.Id, cancellationToken) ||
                        await _context.AssetCoOwnerships.AnyAsync(a => a.PersonId == person.Id, cancellationToken);
                    
                    return !hasLinkedData;
                }

                return true;
            })
            .WithMessage(ValidationMessage.SocialCardLinkedRelationships);

        When(x => !x.Identity.IsLocalCitizen, () =>
        {
            RuleFor(x => x.Identity.SocialCard)
                .Must(sc => string.IsNullOrWhiteSpace(sc))
                .WithMessage(ValidationMessage.SocialCardMustBeEmptyForNonLocal);
        });

        RuleFor(x => x.Basic.Birthdate)
            .Must(AgeHelper.IsAtLeastAge).WithMessage(ValidationMessage.InvalidMinimumAge);

        RuleFor(x => x.Identity)
            .NotNull().WithMessage(ValidationMessage.NotEmpty)
            .SetValidator(new PersonIdentityInfoValidator());

        RuleFor(x => x.Address)
            .NotNull().WithMessage(ValidationMessage.NotEmpty)
            .SetValidator(new PersonAddressInfoValidator(context));

        RuleFor(x => x.Common)
            .SetValidator(new CommonExtraInfoValidator())
            .When(x => x.Common != null);

        RuleFor(x => x.Specific)
            .SetValidator(new PersonSpecificExtraInfoValidator())
            .When(x => x.Specific != null);
    }
    private async Task<bool> BeUniqueSocialCard(string socialCard, Guid? excludePersonId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(socialCard))
            return true;

        return !await _context.People
            .AsNoTracking()
            .AnyAsync(p => p.SocialCard == socialCard && (excludePersonId == null || p.Id != excludePersonId), cancellationToken);
    }
}
