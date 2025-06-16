using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Application.LegalPeople.Models.Commands;
using ArtsakhApp.Application.LegalPeople.Models.Queries;
using ArtsakhApp.Application.LegalPeople.Models.Responses;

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
    Task ChangeStatusAsync(ChangeVerificationStatusCommand request, CancellationToken cancellationToken);
}


