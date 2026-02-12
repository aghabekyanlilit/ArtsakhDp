using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Notifications.Models.Commands;
using ArtsakhApp.Application.Notifications.Models.Queries;
using ArtsakhApp.Application.Notifications.Models.Responses;
using ArtsakhApp.Application.People.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Notifications.Interfaces;

public interface INotificationService
{
    Task<Guid> CreateByFilterAsync(CreateNotificationByFilterCommand request, CancellationToken cancellationToken);

    Task<Guid> CreateByUsersAsync(CreateNotificationByUsersCommand request, CancellationToken cancellationToken);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken);

    Task<PaginatedList<NotificationResponse>> GetPaginatedAsync(GetPaginatedNotificationQuery request,
        CancellationToken cancellationToken);
    
    Task<PaginatedList<PersonForNotificationResponse>> GetPeoplePaginatedAsync(GetNotificationPeopleRequest request,
        CancellationToken cancellationToken);

    Task<NotificationResponse> GetByIdAsync(Guid id, Language language, CancellationToken cancellationToken);

    Task UpdateAsync(Guid id, UpdateNotificationCommand request, CancellationToken cancellationToken);
    Task<Guid> CreateForUserAsync(CreateNotificationForUserCommand command, CancellationToken cancellationToken);
    Task<Guid> CreateTechnicalAsync(
        CreateTechnicalNotificationCommand command,
        CancellationToken cancellationToken);
    Task<PaginatedList<UserNotificationResponse>> GetUserNotificationsAsync(
        GetUserNotificationsQuery request,
        CancellationToken cancellationToken);
    Task<List<TechnicalNotificationResponse>> GetLastTechnicalNotificationsAsync(
        CancellationToken cancellationToken);
}
