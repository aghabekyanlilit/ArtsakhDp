using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.VerificationStatusHistories.Models.Queries;
using ArtsakhApp.Application.VerificationStatusHistories.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.VerificationStatusHistories;
public interface IVerificationStatusHistoryService
{
    Task LogStatusChangeAsync(
        Guid entityId,
        VerificationEntityType entityType,
        VerificationStatus oldStatus,
        VerificationStatus newStatus,
        string? comment,
        CancellationToken cancellationToken);

    Task<PaginatedList<VerificationStatusHistoryResponse>> GetHistoryByEntityIdAsync(
        GetVerificationStatusHistoryByEntityIdQuery request,
        CancellationToken cancellationToken);
}
