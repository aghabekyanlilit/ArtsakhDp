using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application.People.Models.Queries;
using ArtsakhApp.Application.PersonRelationships.Models.Queries;
using ArtsakhApp.Application.PersonRelationships.Models.Responses;
using ArtsakhApp.Domain.Entities;

namespace ArtsakhApp.Application.PersonRelationships;
public partial class PersonRelationshipService
{
    public async Task<FamilyMemberDetailResponse> GetFamilyMemberDetailByIdAsync(
        GetFamilyMemberDetailByIdQuery request,
        CancellationToken cancellationToken)
    {
        var fromPersonId = request.FromPersonId ?? CurrentPersonId;

        var relationship = await context.PersonRelationships
            .AsNoTracking()
            .Where(r => r.FromPersonId == fromPersonId && r.ToPersonId == request.ToPersonId)
            .Select(r => new
            {
                r.RelationshipType,
                r.Language
            })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException(nameof(PersonRelationship), request.ToPersonId);

        var baseDetails = await personQueryService.GetPersonFormDataByIdAsync(new GetPersonDetailBaseByIdQuery
        {
            PersonId = request.ToPersonId,
            Language = relationship.Language
        }, cancellationToken);

        return new FamilyMemberDetailResponse(baseDetails, relationship.RelationshipType);
    }
}
