using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.LegalPeople.Models.Commands;
using ArtsakhApp.Application.LegalPeople.Models.Queries;
using ArtsakhApp.Application.LegalPeople.Models.Responses;
using ArtsakhApp.Application.MovableProperties.Models.Queries;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.LegalPeople;
public interface ILegalPersonService
{
    Task<Guid> CreateAsync(CreateLegalPersonCommand request, CancellationToken cancellationToken);
    Task UpdateAsync(UpdateLegalPersonCommand request, CancellationToken cancellationToken);
    Task<LegalPersonResponse> GetByIdAsync(Guid id, Language language, CancellationToken cancellationToken);
    Task<PaginatedList<LegalPersonInfoResponse>> GetAllPaginatedAsync(
        GetPaginatedLegalPeopleQuery query,
        CancellationToken cancellationToken);
    Task<List<LegalPersonResponse>> GetUserLegalPeopleAsync(
        GetUserLegalPeopleQuery query,
        CancellationToken cancellationToken);
    Task ChangeStatusAsync(ChangeVerificationStatusCommand request, CancellationToken cancellationToken);
    Task<List<CoOwnedLegalPersonResponse>> GetCoOwnedLegalPeopleAsync(
        GetCoOwnedLegalPeopleQuery query,
        CancellationToken cancellationToken);

    Task<List<LegalPersonResponse>> GetFamilyLegalPeopleAsync(
        GetFamilyLegalPeopleQuery query,
        CancellationToken cancellationToken);

    Task<MemoryStream?> ExportLegalPeopleAsync(GetPaginatedLegalPeopleQuery query, CancellationToken cancellationToken);
}


