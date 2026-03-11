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
        GetActiveTechnicalNotificationsQuery request, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;

        var isEmployee = currentUserService.IsEmployee();
        var isCustomer = !isEmployee;

        var notifications = await context.Notifications
         .AsNoTracking()
         .Where(un => un.Category == NotificationCategory.Technical
                      && un.Created <= now
                      && (un.EndDate == null || un.EndDate >= now)
                      && (
                          (isEmployee && un.TargetUserType.HasFlag(NotificationTargetUserType.Employee)) ||
                          (isCustomer && un.TargetUserType.HasFlag(NotificationTargetUserType.Customer))
                      ))
         .OrderByDescending(un => un.Created)
         .Select(un => new
         {
             un.Id,
             un.Created,
             un.StartDate,
             un.EndDate,
             un.Translations
         })
         .ToListAsync(cancellationToken);

        var result = notifications.Select(n =>
        {
            var translation = n.Translations.FirstOrDefault(t => t.Language == request.Language)
                              ?? n.Translations.FirstOrDefault();

            return new BaseTechnicalNotificationResponse
            {
                Id = n.Id,
                Created = n.Created,
                StartDate = n.StartDate,
                EndDate = n.EndDate,
                Title = translation?.Title!,
                Body = translation?.Body!
            };
        }).ToList();

        return result;
    }

    public async Task<PaginatedList<TechnicalNotificationResponse>> GetPaginatedTechnicalNotificationsAsync(
        GetTechnicalNotificationsQuery request,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;

        var query = context.Notifications
            .AsNoTracking()
            .Include(n => n.Translations)
            .Where(n => n.Category == NotificationCategory.Technical);

        if (DateTime.TryParse(request.StartDate, out var startDate))
            query = query.Where(p => p.Created >= startDate.Date);

        if (DateTime.TryParse(request.EndDate, out var endDate))
            query = query.Where(p => p.Created <= endDate.Date);

        query = query.OrderByDescending(n => n.Created);

        var pagedNotifications = await query.PaginatedListAsync(
            request.PageNumber,
            request.PageSize,
            cancellationToken);

        var mappedItems = pagedNotifications.Items.Select(n =>
        {
            var translation = n.Translations.FirstOrDefault(t => t.Language == request.Language);

            return new TechnicalNotificationResponse
            {
                Id = n.Id,
                Title = translation?.Title ?? n.Title,
                Body = translation?.Body ?? n.Body,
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
            };
        }).ToList();

        return new PaginatedList<TechnicalNotificationResponse>(
            mappedItems,
            pagedNotifications.TotalCount,
            request.PageNumber,
            request.PageSize);
    }
}
