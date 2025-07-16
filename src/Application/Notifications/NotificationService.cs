using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Notifications.Models.Requests;
using ArtsakhApp.Application.Notifications.Models.Responses;

namespace ArtsakhApp.Application.Notifications;

public class NotificationService : INotificationService
{
    public Task<Guid> CreateAsync(CreateNotificationRequest request, CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }

    public Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }

    public Task<PaginatedList<NotificationResposne>> GetPaginatedAsync(GetPaginatedNotificationRequest request, CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }

    public Task<NotificationResposne> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }

    public Task UpdateAsync(Guid id, UpdateNotificationRequest request, CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }
}
