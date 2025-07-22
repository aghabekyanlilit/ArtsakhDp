using ArtsakhApp.Application.Notifications.Models.Requests;
using ArtsakhApp.Domain.Entities.Chatting;

namespace ArtsakhApp.Application.Notifications;

public partial class NotificationService
{
    public async Task<Guid> CreateByFilterAsync(CreateNotificationByFilterRequest request,
        CancellationToken cancellationToken)
    {
        var users = personService.GetUsersByFilter(request.Query);
        var notification = new Notification(request.Title, request.Body);
        
        var receivers = await users
            .Select(u => new UserNotification(u.Id, notification.Id))
            .ToListAsync(cancellationToken);
        
        notification.UserNotifications = new List<UserNotification>(receivers.Count);
        
        receivers.ForEach(r=> notification.UserNotifications.Add(r));
        
        await context.Notifications.AddAsync(notification, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        return notification.Id;
    }

    
    //TODO
    public async Task<Guid> CreateByPeopleAsync(CreateNotificationByPeopleRequest request,
        CancellationToken cancellationToken)
    {
        var notification = new Notification(request.Title, request.Body);
        await context.Notifications.AddAsync(notification, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        return notification.Id;
    }
}
