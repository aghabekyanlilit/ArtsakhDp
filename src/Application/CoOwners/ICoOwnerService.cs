using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application.CoOwners.Models.Commands.Create;
using ArtsakhApp.Application.CoOwners.Models.Commands.Update;
using ArtsakhApp.Application.People.Models.Queries;

namespace ArtsakhApp.Application.CoOwners;
public interface ICoOwnerService
{
    Task<Guid> CreateCoOwnerAsync(CreateCoOwnerCommand request, CancellationToken cancellationToken);
    Task UpdateCoOwnerAsync(UpdateCoOwnerCommand request, CancellationToken cancellationToken);

    Task<CoOwnerResponse?> GetCoOwnerBySocialCardAsync(
        GetPersonByIdentityQuery request, 
        CancellationToken cancellationToken);
}
