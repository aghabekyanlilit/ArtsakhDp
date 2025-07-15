using ArtsakhApp.Application.TechnicalNotifications.Models.Requests;

namespace ArtsakhApp.Application.TechnicalNotifications;

public partial class TechnicalNotificationService
{
    public async Task UpdateAsync(Guid id, UpdateTechnicalNotificationRequest request, CancellationToken cancellationToken)
    {
        var notification = await GetEntityByIdAsync(id, cancellationToken);
        
        notification.Body = request.Body;
        notification.Title = request.Title;
        
        await context.SaveChangesAsync(cancellationToken);
    }
}
