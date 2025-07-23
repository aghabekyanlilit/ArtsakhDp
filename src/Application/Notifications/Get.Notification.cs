using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Notifications.Models.Requests;
using ArtsakhApp.Application.Notifications.Models.Responses;
using ArtsakhApp.Domain.Entities.Chatting;

namespace ArtsakhApp.Application.Notifications;

public partial class NotificationService
{
    
    //todo get modification to get all data for admins
    public async Task<NotificationResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var notification = await GetEntityByIdAsync(id, cancellationToken);
        
        //TODO no ownership check 
        return new NotificationResponse(
            notification.Id,
            notification.Title,
            notification.Body,
            notification.CreatedBy,
            notification.Created
        );
    }

    public async Task<PaginatedList<NotificationResponse>> GetPaginatedAsync(GetPaginatedNotificationRequest request,
        CancellationToken cancellationToken)
    {
        //TODO no filtration
        return await context.Notifications
            .AsNoTracking()
            .OrderByDescending(t => t.Created)
            .Where(n => n.UserNotifications.Any(un => un.UserId == currentUserService.Id))
            .Select(t => new NotificationResponse(t.Id, t.Title, t.Body, t.CreatedBy, t.Created))
            .PaginatedListAsync(request.PageNumber, request.PageSize, cancellationToken);
    }

    private async Task<Notification> GetEntityByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var notification = await context.Notifications
            .FirstOrDefaultAsync(n =>
                n.Id == id &&
                n.UserNotifications.Any(un => un.UserId == currentUserService.Id), cancellationToken);

        if (notification == null)
        {
            throw new NotFoundException(nameof(Notification), id);
        }

        return notification;
    }
}
