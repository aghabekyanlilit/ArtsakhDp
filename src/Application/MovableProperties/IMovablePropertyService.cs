using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Application.MovableProperties.Models.Commands;
using ArtsakhApp.Application.MovableProperties.Models.Queries;
using ArtsakhApp.Application.MovableProperties.Models.Responses;

namespace ArtsakhApp.Application.MovableProperties;
public interface IMovablePropertyService
{
    Task<Guid> CreateAsync(ParsedCreateMovablePropertyRequest request, CancellationToken cancellationToken);
    Task UpdateAsync(ParsedUpdateMovablePropertyRequest request, CancellationToken cancellationToken);
    Task<MovablePropertyResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<PaginatedList<MovablePropertyResponse>> GetAllPaginatedAsync(
        PaginatedQuery query,
        CancellationToken cancellationToken);
    Task<List<MovablePropertyResponse>> GetUserMovablePropertiesAsync(
       GetUserMovablePropertiesQuery query,
       CancellationToken cancellationToken);
    Task ChangeStatusAsync(ChangeVerificationStatusCommand request, CancellationToken cancellationToken);
}


