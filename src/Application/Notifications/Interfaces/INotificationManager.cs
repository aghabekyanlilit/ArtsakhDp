using ArtsakhApp.Application.Notifications.Models.Commands;

namespace ArtsakhApp.Application.Notifications.Interfaces;

public interface  INotificationManager
{
    Task UpdateAsync(Guid id, UpdateNotificationCommand request, CancellationToken cancellationToken);
    Task UpdateTechnicalAsync(Guid id, UpdateTechnicalNotificationCommand request, CancellationToken cancellationToken);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken);
    Task DeleteTechnicalAsync(Guid id, CancellationToken cancellationToken);
}
