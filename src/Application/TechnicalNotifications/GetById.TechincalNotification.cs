using ArtsakhApp.Application.TechnicalNotifications.Models.Responses;

namespace ArtsakhApp.Application.TechnicalNotifications;

public partial class TechnicalNotificationService
{
    public async Task<TechnicalNotificationResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var notification = await GetEntityByIdAsync(id, cancellationToken);

        return new TechnicalNotificationResponse(
            notification.Id,
            notification.Title,
            notification.Body,
            notification.CreatedBy,
            notification.Created
        );
    }
}
