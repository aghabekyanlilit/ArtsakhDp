using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Lands.Models.Queries;
using ArtsakhApp.Application.MovableProperties.Models.Commands;
using ArtsakhApp.Application.MovableProperties.Models.Queries;
using ArtsakhApp.Application.MovableProperties.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.MovableProperties;
public interface IMovablePropertyService
{
    Task<Guid> CreateAsync(CreateMovablePropertyCommand request, CancellationToken cancellationToken);
    Task UpdateAsync(UpdateMovablePropertyCommand request, CancellationToken cancellationToken);
    Task<MovablePropertyResponse> GetByIdAsync(Guid id, Language language, CancellationToken cancellationToken);
    Task<PaginatedList<MovablePropertyInfoResponse>> GetAllPaginatedAsync(
        GetPaginatedMovablePropertiesQuery query,
        CancellationToken cancellationToken);
    Task<List<MovablePropertyResponse>> GetUserMovablePropertiesAsync(
       GetUserMovablePropertiesQuery query,
       CancellationToken cancellationToken);
    Task ChangeStatusAsync(ChangeVerificationStatusCommand request, CancellationToken cancellationToken);

    Task<List<CoOwnedMovablePropertyResponse>> GetCoOwnedMovablePropertiesAsync(
       GetCoOwnedMovablePropertiesQuery query,
       CancellationToken cancellationToken);

    Task<List<MovablePropertyResponse>> GetFamilyMovablePropertiesAsync(
        GetFamilyMovablePropertiesQuery query,
        CancellationToken cancellationToken);

    Task<MemoryStream?> ExportMovablePropertiesAsync(GetPaginatedMovablePropertiesQuery query, CancellationToken cancellationToken);
}


