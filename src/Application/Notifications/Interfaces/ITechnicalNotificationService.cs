using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Notifications.Models.Queries;
using ArtsakhApp.Application.Notifications.Models.Responses;

namespace ArtsakhApp.Application.Notifications.Interfaces;

public interface ITechnicalNotificationService
{
    Task<List<BaseTechnicalNotificationResponse>> GetActiveTechnicalNotificationsAsync(CancellationToken cancellationToken);

    Task<PaginatedList<TechnicalNotificationResponse>> GetPaginatedTechnicalNotificationsAsync(GetTechnicalNotificationsQuery request, CancellationToken cancellationToken);
}
