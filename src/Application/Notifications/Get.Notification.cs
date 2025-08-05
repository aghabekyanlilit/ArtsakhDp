using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Extensions;
using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Notifications.Models.Requests;
using ArtsakhApp.Application.Notifications.Models.Responses;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Entities.Chatting;

namespace ArtsakhApp.Application.Notifications;

public partial class NotificationService
{
    public async Task<NotificationResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var notification = await GetEntityByIdAsync(id, cancellationToken);

        return new NotificationResponse(
            notification.Id,
            notification.Title,
            notification.Body,
            notification.CreatedBy,
            notification.Created,
            notification.SendingTypes.ToNotificationSendingTypeEnum()
        );
    }

    public async Task<PaginatedList<NotificationResponse>> GetPaginatedAsync(GetPaginatedNotificationRequest request,
        CancellationToken cancellationToken)
    {
        var notificationsQuery = context.Notifications.AsNoTracking();

        notificationsQuery = FilterOwnershipByRoles(notificationsQuery, [Roles.User, Roles.Secretary]);
        notificationsQuery = FilterNotificationsByQuery(notificationsQuery, request);

        return await notificationsQuery
            .Select(t => new NotificationResponse(
                t.Id,
                t.Title,
                t.Body,
                t.CreatedBy,
                t.Created,
                t.SendingTypes.ToNotificationSendingTypeEnum()))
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

    private IQueryable<Notification> FilterOwnershipByRoles(
        IQueryable<Notification> notificationsQuery, string[] roles)
    {
        if (roles.Any(currentUserService.IsInRole))
        {
            return notificationsQuery
                .Where(n => n.UserNotifications.Any(un => un.UserId == currentUserService.Id));
        }

        return notificationsQuery;
    }

    private IQueryable<Notification> FilterNotificationsByQuery(IQueryable<Notification> notificationsQuery,
        GetPaginatedNotificationRequest request)
    {
        if (DateTime.TryParse(request.CreatedStart, out var startDate))
            notificationsQuery = notificationsQuery.Where(n => n.Created >= startDate.Date);

        if (DateTime.TryParse(request.CreatedEnd, out var endDate))
            notificationsQuery = notificationsQuery.Where(n => n.Created <= endDate.Date);

        if (request.SendingTypes.Count != 0)
        {
            var sendingTypes = request.SendingTypes.Select(s => s.ToString());
            notificationsQuery = notificationsQuery
                .Where(n => n.SendingTypes.Any(type => sendingTypes.Contains(type)));
        }

        if (!string.IsNullOrWhiteSpace(request.Title))
        {
            var searchTerm = request.Title.ToLowerInvariant();
            notificationsQuery = notificationsQuery.Where(x => x.Title.ToLowerInvariant().Contains(searchTerm));
        }

        return notificationsQuery;
    }
}
