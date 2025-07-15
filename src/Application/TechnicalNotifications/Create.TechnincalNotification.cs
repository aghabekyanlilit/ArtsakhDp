using ArtsakhApp.Application.TechnicalNotifications.Models;
using ArtsakhApp.Application.TechnicalNotifications.Models.Requests;
using ArtsakhApp.Domain.Entities.Chatting;

namespace ArtsakhApp.Application.TechnicalNotifications;

public partial class TechnicalNotificationService
{
    public async Task<Guid> CreateAsync(CreateTechnicalNotificationRequest request, CancellationToken cancellationToken)
    {
        var notification = new TechnicalNotification(request.Title, currentUserService.Id!, request.Body);
        
        await context.TechnicalNotifications.AddAsync(notification, cancellationToken);
        
        //TODO async message send to email / sms
        
        await context.SaveChangesAsync(cancellationToken);
        
        return notification.Id;
    }
}
