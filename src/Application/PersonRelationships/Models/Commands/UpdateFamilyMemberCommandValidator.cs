using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.People.Models.Commands.Shared.Validators;

namespace ArtsakhApp.Application.PersonRelationships.Models.Commands;
public class UpdateFamilyMemberCommandValidator : AbstractValidator<UpdateFamilyMemberCommand>
{
    public UpdateFamilyMemberCommandValidator(
        IApplicationDbContext context)
    {
        RuleFor(x => x.PersonRequest)
            .NotNull().WithMessage(ValidationMessage.NotEmpty)
            .SetValidator((command, personRequest) =>
                new PersonDetailsCommandValidator(
                    context,
                    excludePersonId: command.ToPersonId));

        RuleFor(x => x.RelationshipType)
            .IsInEnum().WithMessage(ValidationMessage.InvalidRelationshipType);
    }
}
