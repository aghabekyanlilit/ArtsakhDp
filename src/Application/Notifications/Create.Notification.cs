using ArtsakhApp.Application.Notifications.Models.Requests;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Entities.Chatting;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Notifications;

public partial class NotificationService
{
    public async Task<Guid> CreateByFilterAsync(CreateNotificationByFilterRequest request,
        CancellationToken cancellationToken)
    {
        var users = personService.GetUsersForNotification(request.Query);

        var notification = CreateNotificationEntity(request.Title, request.Body, request.SendingTypes);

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
        var notification = CreateNotificationEntity(request.Title, request.Body, request.SendingTypes);

        notification.UserNotifications = request.People
            .Where(p => p.UserId != null)
            .Select(p => new UserNotification(p.UserId!, notification.Id))
            .ToList();

        await context.Notifications.AddAsync(notification, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        //todo sendgrid
        return notification.Id;
    }

    private Notification CreateNotificationEntity(string title, string? body,
        ISet<NotificationSendingType> sendingTypes)
    {
        return new Notification(title, body) { SendingTypes = sendingTypes.Select(s => s.ToString()).ToHashSet() };
    }
}
