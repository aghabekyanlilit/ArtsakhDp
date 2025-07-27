namespace ArtsakhApp.Application.Notifications;

public partial class NotificationService
{
    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var notification = await GetEntityByIdAsync(id, cancellationToken);
        context.Notifications.Remove(notification);
        await context.SaveChangesAsync(cancellationToken);
    }
}
