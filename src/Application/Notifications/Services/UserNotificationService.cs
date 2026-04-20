using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application._Common.Extensions;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Helpers.Translation;
using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.Notifications.Interfaces;
using ArtsakhApp.Application.Notifications.Models.Commands;
using ArtsakhApp.Application.Notifications.Models.Queries;
using ArtsakhApp.Application.Notifications.Models.Responses;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Notifications.Services;

public class UserNotificationService(
    IApplicationDbContext context,
    ICurrentUserService currentUserService) : IUserNotificationService
{
    public async Task<PaginatedList<UserNotificationResponse>> GetUserNotificationsAsync(
        GetUserNotificationsQuery request,
        CancellationToken cancellationToken)
    {
        var baseQuery = context.UserNotifications
            .AsNoTracking()
            .Where(un => un.UserId == currentUserService.Id);

        baseQuery = request.Filter switch
        {
            NotificationFilterType.Unread => baseQuery.Where(un => !un.IsRead),
            _ => baseQuery
        };

        var pageNumber = (request.SkipCount / ConstantVariables.PaginationPageSize) + 1;

        var query = baseQuery
            .OrderBy(un => un.IsRead)
            .ThenByDescending(un => un.Notification.Created)
            .Select(un => new UserNotificationResponse
            {
                Id = un.Notification.Id,
                Title = un.Notification.Title,
                Body = un.Notification.Body,
                Params = un.Notification.Params,
                CreatedAt = un.Notification.Created,
                IsRead = un.IsRead
            });

        return await query.PaginatedListAsync(
            pageNumber,
            ConstantVariables.PaginationPageSize,
            cancellationToken);
    }

    public async Task<PaginatedList<PersonalNotificationResponse>> GetPersonalNotificationsForUserAsync(
       GetUserNotificationsForUserQuery request,
       CancellationToken cancellationToken)
    {
        var langCode = LanguageHelper.ToCode(request.Language);
        var userId = request.UserId?.Trim();

        string[] excludedVerificationTitles =
        {
            "nots.verificationApprovedTitle",
            "nots.verificationRejectedTitle",
            "nots.familyApprovedTitle",
            "nots.familyRejectedTitle"
        };

        var query = context.UserNotifications
            .AsNoTracking()
            .Where(un => (string.IsNullOrEmpty(request.UserId) || un.UserId == userId)
                             && un.Notification.Category == NotificationCategory.Personal
                             && un.Notification.NotificationUserFilter == null
                             && !excludedVerificationTitles.Contains(un.Notification.Title));

        if (request.IsRead.HasValue)
            query = query.Where(un => un.IsRead == request.IsRead.Value);

        if (DateTime.TryParse(request.FromCreated, out var fromDate))
            query = query.Where(a => a.Notification.Created.Date >= fromDate.Date);

        if (DateTime.TryParse(request.ToCreated, out var toDate))
            query = query.Where(a => a.Notification.Created.Date <= toDate.Date);

        if (!string.IsNullOrWhiteSpace(request.SocialCard))
        {
            var socialCard = request.SocialCard.Trim().ToLower();
            query = query.Where(un => un.User.Person.SocialCard != null && un.User.Person.SocialCard.ToLower().Contains(socialCard));
        }

        if (!string.IsNullOrWhiteSpace(request.FirstName))
        {
            var firstName = request.FirstName.Trim().ToLower();
            query = query.Where(un =>
                un.User.Person.PersonTranslations.Any(t => t.FirstName.ToLower().Contains(firstName))
            );
        }

        if (!string.IsNullOrWhiteSpace(request.LastName))
        {
            var lastName = request.LastName.Trim().ToLower();
            query = query.Where(un =>
                un.User.Person.PersonTranslations.Any(t => t.LastName.ToLower().Contains(lastName))
            );
        }

        if (!string.IsNullOrWhiteSpace(request.MiddleName))
        {
            var middleName = request.MiddleName.Trim().ToLower();
            query = query.Where(un =>
                un.User.Person.PersonTranslations.Any(t => t.MiddleName.ToLower().Contains(middleName))
            );
        }

        query = query.OrderByDescending(un => un.Notification.Created);

        var pagedNotifications = await query
            .Select(un => new
            {
                un.Id,
                un.IsRead,
                un.Notification.Title,
                un.Notification.Body,
                un.Notification.Params,
                un.Notification.Created,
                un.UserId,
                un.User.PersonId,
                un.User.Person.SocialCard,
                PersonTranslations = un.User.Person.PersonTranslations.ToList(),
                SendingTypes = un.Notification.SendingTypes.ToNotificationSendingTypeEnum(),
                un.UserEmail,
                un.UserPhoneNumber,
                un.EmailState,
                un.SmsState,
                un.InAppState,
                CreatedById = un.Notification.CreatedBy
            })
            .PaginatedListAsync(request.PageNumber, request.PageSize, cancellationToken);

        var creatorIds = pagedNotifications.Items
            .Select(n => n.CreatedById)
            .Where(id => id != null)
            .Distinct()
            .ToList();

        var creators = await context.Users
            .AsNoTracking()
            .Where(u => creatorIds.Contains(u.Id))
            .Include(u => u.EmployeeProfile)
            .ToListAsync(cancellationToken);

        var responseItems = pagedNotifications.Items.Select(un =>
        {
            var creator = creators.FirstOrDefault(c => c.Id == un.CreatedById);

            var createdByFullName = creator != null
                ? (creator.EmployeeProfile != null
                    ? $"{creator.EmployeeProfile.FirstName} {creator.EmployeeProfile.LastName}"
                    : creator.UserName)
                : string.Empty;

            var fullName = TranslationHelper.GetFullName(un.PersonTranslations, langCode, true);

            return new PersonalNotificationResponse
            {
                Id = un.Id,
                Title = un.Title,
                Body = un.Body,
                Params = un.Params,
                CreatedAt = un.Created,
                IsRead = un.IsRead,
                FullName = fullName,
                SocialCard = un.SocialCard,
                CreatedByFullName = createdByFullName ?? string.Empty,
                UserId = un.UserId,
                SendingTypes = un.SendingTypes,
                Email = un.UserEmail,
                PhoneNumber = un.UserPhoneNumber,
                EmailState = un.EmailState,
                SmsState = un.SmsState,
                InAppState = un.InAppState
            };
        }).ToList();

        return new PaginatedList<PersonalNotificationResponse>(
            responseItems,
            pagedNotifications.TotalCount,
            request.PageNumber,
            request.PageSize
        );
    }

    public async Task<int> GetUnreadNotificationsCountAsync(CancellationToken cancellationToken)
    {
        return await context.UserNotifications
           .Where(x => x.UserId == currentUserService.Id && !x.IsRead)
           .CountAsync(cancellationToken);
    }

    public async Task MarkAsReadAsync(MarkAsReadCommand command, CancellationToken cancellationToken)
    {
        var userNotification = await context.UserNotifications
            .FirstOrDefaultAsync(u => u.NotificationId == command.NotificationId && u.UserId == currentUserService.Id, cancellationToken);

        if (userNotification != null)
        {
            userNotification.IsRead = true;
            userNotification.ReadAt = DateTimeOffset.UtcNow;
            await context.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task MarkAllAsReadAsync(CancellationToken cancellationToken)
    {
        var notifications = await context.UserNotifications
            .Where(u => u.UserId == currentUserService.Id && !u.IsRead)
            .ToListAsync(cancellationToken);

        foreach (var n in notifications)
        {
            n.IsRead = true;
            n.ReadAt = DateTimeOffset.UtcNow;
        }

        await context.SaveChangesAsync(cancellationToken);
    }
}
