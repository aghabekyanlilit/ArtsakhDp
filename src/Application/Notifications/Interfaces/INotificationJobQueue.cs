namespace ArtsakhApp.Application.Notifications.Interfaces;

public interface INotificationJobQueue
{
    void Enqueue(Guid notificationId);
    IAsyncEnumerable<Guid> DequeueAllAsync(CancellationToken cancellationToken);
}
