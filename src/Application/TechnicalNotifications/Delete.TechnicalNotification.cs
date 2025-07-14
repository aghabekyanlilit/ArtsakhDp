namespace ArtsakhApp.Application.TechnicalNotifications;

public partial class TechnicalNotificationService
{
    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var notification = await GetEntityByIdAsync(id, cancellationToken);
        context.TechnicalNotifications.Remove(notification);
        await context.SaveChangesAsync(cancellationToken);
    }
}
