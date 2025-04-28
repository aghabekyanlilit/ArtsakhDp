using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Application.PersonRelationships.Models;

namespace ArtsakhApp.Application.PersonRelationships;
public interface IPersonRelationshipService
{
    Task<Result> AddFamilyMembersAsync(AddFamilyMembersRequest request, CancellationToken cancellationToken);
}
