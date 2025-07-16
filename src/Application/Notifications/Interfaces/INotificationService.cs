using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Notifications.Models.Requests;
using ArtsakhApp.Application.Notifications.Models.Responses;

namespace ArtsakhApp.Application.Notifications;

public interface INotificationService
{
    Task<Guid> CreateAsync(CreateNotificationRequest request, CancellationToken cancellationToken);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken);

    Task<PaginatedList<NotificationResposne>> GetPaginatedAsync(GetPaginatedNotificationRequest request,
        CancellationToken cancellationToken);

    Task<NotificationResposne> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    
    Task UpdateAsync(Guid id, UpdateNotificationRequest request, CancellationToken cancellationToken);
}
