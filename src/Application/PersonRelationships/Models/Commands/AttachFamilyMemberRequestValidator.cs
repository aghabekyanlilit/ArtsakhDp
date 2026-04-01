using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application.DbContexts;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace ArtsakhApp.Application.PersonRelationships.Models.Commands;

public class AttachFamilyMemberRequestValidator : AbstractValidator<AttachFamilyMemberRequest>
{
    private readonly IApplicationDbContext _context;

    public AttachFamilyMemberRequestValidator(IApplicationDbContext context)
    {
        _context = context;

        RuleFor(x => x.PersonId)
            .MustAsync(NotBeMergedPerson)
            .WithMessage(ValidationMessage.MergedPersonNotAllowed);

        RuleFor(x => x.RelationshipType)
            .IsInEnum().WithMessage(ValidationMessage.InvalidRelationshipType);
    }

    private async Task<bool> NotBeMergedPerson(Guid personId, CancellationToken cancellationToken)
    {
        return !await _context.People
            .AnyAsync(p => p.Id == personId && p.MergedToPersonId != null, cancellationToken);
    }
}
