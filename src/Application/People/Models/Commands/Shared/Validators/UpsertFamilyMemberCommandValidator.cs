using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application.DbContexts;

namespace ArtsakhApp.Application.People.Models.Commands.Shared.Validators;
public class UpsertFamilyMemberCommandValidator : AbstractValidator<UpsertFamilyMemberCommand>
{
    private readonly IApplicationDbContext _context;
    private readonly Guid? _excludePersonId;
    public UpsertFamilyMemberCommandValidator(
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

        When(x => !x.Identity.IsLocalCitizen, () =>
        {
            RuleFor(x => x.Identity.SocialCard)
                .Must(sc => string.IsNullOrWhiteSpace(sc))
                .WithMessage(ValidationMessage.SocialCardMustBeEmptyForNonLocal);
        });

        RuleFor(x => x.Identity)
            .NotNull().WithMessage(ValidationMessage.NotEmpty)
            .SetValidator(new PersonIdentityInfoValidator());

        RuleFor(x => x.Address)
            .NotNull().WithMessage(ValidationMessage.NotEmpty)
            .SetValidator(new PersonAddressInfoValidator(context));

        RuleFor(x => x.Common)
           .SetValidator(new CommonExtraInfoValidator())
           .When(x => x.Common != null);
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
