using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.Notifications.Interfaces;
using ArtsakhApp.Application.Notifications.Models.Queries;
using ArtsakhApp.Application.Notifications.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Notifications.Services;

public class TechnicalNotificationService(
    IApplicationDbContext context,
    ICurrentUserService currentUserService) : ITechnicalNotificationService
{
    public async Task<List<BaseTechnicalNotificationResponse>> GetActiveTechnicalNotificationsAsync(
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;

        var isEmployee = currentUserService.IsEmployee();
        var isCustomer = !isEmployee;

        var notifications = await context.Notifications
            .AsNoTracking()
            .Where(un => un.Category == NotificationCategory.Technical
                         && (un.StartDate == null || un.StartDate <= now)
                         && (un.EndDate == null || un.EndDate >= now)
                         && (
                             (isEmployee && un.TargetUserType.HasFlag(NotificationTargetUserType.Employee)) ||
                             (isCustomer && un.TargetUserType.HasFlag(NotificationTargetUserType.Customer))
                         ))
            .OrderByDescending(un => un.StartDate)
            .Select(un => new BaseTechnicalNotificationResponse
            {
                Id = un.Id,
                Title = un.Title,
                Body = un.Body,
                Created = un.Created,
                StartDate = un.StartDate,
                EndDate = un.EndDate
            })
            .ToListAsync(cancellationToken);

        return notifications;
    }

    public async Task<PaginatedList<TechnicalNotificationResponse>> GetPaginatedTechnicalNotificationsAsync(
        GetTechnicalNotificationsQuery request,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;

        var query = context.Notifications
            .AsNoTracking()
            .Where(n => n.Category == NotificationCategory.Technical)
            .OrderByDescending(n => n.Created)
            .Select(n => new TechnicalNotificationResponse
            {
                Id = n.Id,
                Title = n.Title,
                Body = n.Body,
                Created = n.Created,
                StartDate = n.StartDate,
                EndDate = n.EndDate,
                TargetUserType = n.TargetUserType,
                Status =
                    n.StartDate.HasValue && now < n.StartDate.Value
                        ? NotificationStatus.Pending
                        : n.EndDate.HasValue && now > n.EndDate.Value
                            ? NotificationStatus.Expired
                            : NotificationStatus.Active
            });

        return await query.PaginatedListAsync(
            request.PageNumber,
            request.PageSize,
            cancellationToken);
    }
}
