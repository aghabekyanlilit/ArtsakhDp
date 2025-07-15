using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.TechnicalNotifications.Models.Requests;
using ArtsakhApp.Application.TechnicalNotifications.Models.Responses;

namespace ArtsakhApp.Application.TechnicalNotifications.Interfaces;

public interface ITechnicalNotificationService
{
    Task<Guid> CreateAsync(CreateTechnicalNotificationRequest request, CancellationToken cancellationToken);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken);

    Task<PaginatedList<TechnicalNotificationResposne>> GetPaginatedAsync(GetPaginatedTechnicalNotificationRequest request,
        CancellationToken cancellationToken);

    Task<TechnicalNotificationResposne> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task UpdateAsync(Guid id, UpdateTechnicalNotificationRequest request, CancellationToken cancellationToken);
}
