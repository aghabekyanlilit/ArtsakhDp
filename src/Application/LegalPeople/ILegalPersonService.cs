using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Application.LegalPeople.Models;
using ArtsakhApp.Application.LegalPeople.Responses;

namespace ArtsakhApp.Application.LegalPeople;
public interface ILegalPersonService
{
    Task<Guid> CreateAsync(ParsedCreateLegalPersonRequest request, CancellationToken cancellationToken);
    Task UpdateAsync(ParsedUpdateLegalPersonRequest request, CancellationToken cancellationToken);
    Task<LegalPersonResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<PaginatedList<LegalPersonResponse>> GetAllPaginatedAsync(
        GetPaginatedLegalPeopleQuery query,
        CancellationToken cancellationToken);
    Task<List<LegalPersonResponse>> GetUserLegalPeopleAsync(
        GetUserLegalPeopleQuery query,
        CancellationToken cancellationToken);
}


