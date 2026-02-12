using ArtsakhApp.Application.Notifications.Models.Commands;

namespace ArtsakhApp.Application.Notifications;

public partial class NotificationService
{
    public async Task MarkAsReadAsync(MarkAsReadCommand command, CancellationToken cancellationToken)
    {
        var userNotification = await context.UserNotifications
            .FirstOrDefaultAsync(u => u.NotificationId == command.NotificationId && u.UserId == currentUserService.Id, cancellationToken);

        if (userNotification != null)
        {
            userNotification.IsRead = true;
            userNotification.ReadAt = DateTimeOffset.UtcNow;
            await context.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task MarkAllAsReadAsync(CancellationToken cancellationToken)
    {
        var notifications = await context.UserNotifications
            .Where(u => u.UserId == currentUserService.Id && !u.IsRead)
            .ToListAsync(cancellationToken);

        foreach (var n in notifications)
        {
            n.IsRead = true;
            n.ReadAt = DateTimeOffset.UtcNow;
        }

        await context.SaveChangesAsync(cancellationToken);
    }
}
