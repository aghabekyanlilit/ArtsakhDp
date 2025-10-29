using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application.CoOwners.Models.Commands.Create;
using ArtsakhApp.Application.CoOwners.Models.Commands.Update;
using ArtsakhApp.Application.CoOwners.Models.Queries;
using ArtsakhApp.Application.People.Models.Queries;

namespace ArtsakhApp.Application.CoOwners;
public interface ICoOwnerService
{
    Task<CoOwnerResponse> CreateCoOwnerAsync(CreateCoOwnerCommand request, CancellationToken cancellationToken);
    Task UpdateCoOwnerAsync(UpdateCoOwnerCommand request, CancellationToken cancellationToken);
    Task<Result<CoOwnerResponse?>> GetCoOwnerBySocialCardAsync(
        GetPersonByIdentityQuery request, 
        CancellationToken cancellationToken);

    Task<PaginatedList<CoOwnerResponse>> GetCoOwnersAsync(
        GetCoOwnersQuery query,
        CancellationToken cancellationToken);
}
