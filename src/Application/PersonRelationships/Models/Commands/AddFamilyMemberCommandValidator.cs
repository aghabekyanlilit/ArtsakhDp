using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.People.Models.Commands.Shared.Validators;

namespace ArtsakhApp.Application.PersonRelationships.Models.Commands;
public class AddFamilyMemberCommandValidator : AbstractValidator<AddFamilyMemberCommand>
{
    public AddFamilyMemberCommandValidator(
        IApplicationDbContext context)
    {
        RuleFor(x => x.Person)
            .NotNull().WithMessage(ValidationMessage.NotEmpty)
            .SetValidator(new UpsertFamilyMemberCommandValidator(context, excludePersonId: null));

        RuleFor(x => x.RelationshipType)
            .IsInEnum().WithMessage(ValidationMessage.InvalidRelationshipType);
    }
}
