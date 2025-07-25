using ArtsakhApp.Application.Notifications.Models.Requests;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Entities.Chatting;

namespace ArtsakhApp.Application.Notifications;

public partial class NotificationService
{
    public async Task<Guid> CreateByFilterAsync(CreateNotificationByFilterRequest request,
        CancellationToken cancellationToken)
    {
        var users = personService.GetUsersForNotification(request.Query);
        //todo include sending types
        var notification = new Notification(request.Title, request.Body);

        var receivers = await users
            .Select(u => new UserNotification(u.Id, notification.Id))
            .ToListAsync(cancellationToken);

        notification.UserNotifications = new List<UserNotification>(receivers.Count);

        //TODO requires batch UserNotifications creation and notification sending
        receivers.ForEach(r => notification.UserNotifications.Add(r));

        await emailSenderService.SendBatchEmailsAsync(new List<string>(), new List<string>(), "", "");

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

        //return notification.Id;

        throw new NotImplementedException();
    }
}
