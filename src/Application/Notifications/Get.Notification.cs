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
    private readonly string[] _notificationWriterRoles = [Roles.Admin, Roles.SuperAdmin];
    private bool IsInWriterRole => _notificationWriterRoles.Any(currentUserService.IsInRole);

    public async Task<NotificationResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var notification = await GetEntityByIdAsync(id, cancellationToken);
        var notificationUserFilter = notification.NotificationUserFilter;

        return new NotificationResponse(
            notification.Id,
            notification.Title,
            notification.Body,
            notification.CreatedBy,
            notification.Created,
            notification.SendingTypes.ToNotificationSendingTypeEnum(),
            notificationUserFilter == null
                ? null
                : new NotificationUserFilterResponse()
                {
                    Id = notificationUserFilter.Id,
                    BirthdateStart = notificationUserFilter.BirthdateStart,
                    BirthdateEnd = notificationUserFilter.BirthdateEnd,
                    Gender = notificationUserFilter.Gender,
                    Status = notificationUserFilter.Status,
                    RegistrationAddressRepublicId = notificationUserFilter.RegistrationAddressRepublicId,
                    RegistrationAddressProvinceId = notificationUserFilter.RegistrationAddressProvinceId,
                    RegistrationAddressCommunityId = notificationUserFilter.RegistrationAddressCommunityId,
                    ResidentialAddressRepublicId = notificationUserFilter.ResidentialAddressRepublicId,
                    ResidentialAddressProvinceId = notificationUserFilter.ResidentialAddressProvinceId,
                    ResidentialAddressCommunityId = notificationUserFilter.ResidentialAddressCommunityId,
                    BirthplaceRepublicId = notificationUserFilter.BirthplaceRepublicId,
                    BirthplaceProvinceId = notificationUserFilter.BirthplaceProvinceId,
                    BirthplaceCommunityId = notificationUserFilter.BirthplaceCommunityId
                }
        );
    }

    public async Task<PaginatedList<NotificationResponse>> GetPaginatedAsync(GetPaginatedNotificationRequest request,
        CancellationToken cancellationToken)
    {
        var notificationsQuery = context.Notifications.AsNoTracking();

        notificationsQuery = FilterOwnershipByRoles(notificationsQuery);
        notificationsQuery = FilterNotificationsByQuery(notificationsQuery, request);

        return await notificationsQuery
            .Select(t => new NotificationResponse(
                t.Id,
                t.Title,
                t.Body,
                t.CreatedBy,
                t.Created,
                t.SendingTypes.ToNotificationSendingTypeEnum(),
                null))
            .PaginatedListAsync(request.PageNumber, request.PageSize, cancellationToken);
    }

    private async Task<Notification> GetEntityByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var notification = await context.Notifications
            .Include(n => n.NotificationUserFilter)
            .FirstOrDefaultAsync(n =>
                n.Id == id &&
                (IsInWriterRole || n.UserNotifications.Any(un => un.UserId == currentUserService.Id)), cancellationToken);

        if (notification == null)
        {
            throw new NotFoundException(nameof(Notification), id);
        }

        return notification;
    }

    private IQueryable<Notification> FilterOwnershipByRoles(
        IQueryable<Notification> notificationsQuery)
    {
        if (!IsInWriterRole)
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
            var searchTerm = request.Title.ToLower();
            notificationsQuery = notificationsQuery.Where(x => x.Title.ToLower().Contains(searchTerm));
        }

        return notificationsQuery;
    }
}
