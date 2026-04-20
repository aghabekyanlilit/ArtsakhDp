using System.Threading.Channels;
using ArtsakhApp.Application.Notifications.Interfaces;

namespace ArtsakhApp.Infrastructure._Common.Workers;

public class NotificationJobQueue : INotificationJobQueue
{
    private readonly Channel<Guid> _channel = Channel.CreateBounded<Guid>(
        new BoundedChannelOptions(1000)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
            SingleWriter = false
        });

    public void Enqueue(Guid notificationId)
        => _channel.Writer.TryWrite(notificationId);

    public IAsyncEnumerable<Guid> DequeueAllAsync(CancellationToken cancellationToken)
        => _channel.Reader.ReadAllAsync(cancellationToken);
}
