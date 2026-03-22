using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.People.Models.Commands.Shared.Validators;

namespace ArtsakhApp.Application.CoOwners.Models.Commands.Create;
public class CreateCoOwnerCommandValidator : AbstractValidator<CreateCoOwnerCommand>
{
    private readonly IApplicationDbContext _context;
    public CreateCoOwnerCommandValidator(IApplicationDbContext context)
    {
        _context = context;

        RuleFor(x => x.Basic)
            .NotNull().WithMessage(ValidationMessage.NotEmpty)
            .SetValidator(new PersonBasicCommandValidator());

        //When(x => x.Basic.IsLocalCitizen, () =>
        //{
        //    RuleFor(x => x.Basic.SocialCard)
        //        .Cascade(CascadeMode.Stop)
        //        .NotEmpty().WithMessage(ValidationMessage.SocialCardRequiredForLocal)
        //        .Matches(ValidationPattern.SocialCard)
        //        .WithMessage(ValidationMessage.InvalidSocialCard)
        //        .MustAsync((person, socialCard, cancellationToken) => BeUniqueSocialCard(socialCard, cancellationToken))
        //        .WithMessage(ValidationMessage.SocialCardExists);
        //});

        //When(x => !x.Basic.IsLocalCitizen, () =>
        //{
        //    RuleFor(x => x.Basic.SocialCard)
        //        .Must(sc => string.IsNullOrWhiteSpace(sc))
        //        .WithMessage(ValidationMessage.SocialCardMustBeEmptyForNonLocal);
        //});
    }

    private async Task<bool> BeUniqueSocialCard(string socialCard, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(socialCard))
            return true;

        return !await _context.People
            .AsNoTracking()
            .AnyAsync(p => p.SocialCard == socialCard, cancellationToken);
    }
}
