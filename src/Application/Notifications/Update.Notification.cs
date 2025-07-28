using ArtsakhApp.Application.Notifications.Models.Requests;

namespace ArtsakhApp.Application.Notifications;

public partial class NotificationService
{
    public async Task UpdateAsync(Guid id, UpdateNotificationRequest request, CancellationToken cancellationToken)
    {
        var notification = await GetEntityByIdAsync(id, cancellationToken);
        
        notification.Body = request.Body;
        notification.Title = request.Title;
        
        await context.SaveChangesAsync(cancellationToken);
    }
}
