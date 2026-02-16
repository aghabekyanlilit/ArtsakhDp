using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Notifications.Models.Queries;
using ArtsakhApp.Application.Notifications.Models.Responses;
using ArtsakhApp.Application.People.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Notifications.Interfaces;

public interface INotificationReader
{
    Task<NotificationResponse> GetByIdAsync(Guid id, Language language, CancellationToken cancellationToken);

    Task<PaginatedList<NotificationResponse>> GetPaginatedAsync(GetPaginatedNotificationQuery request, CancellationToken cancellationToken);

    Task<PaginatedList<PersonForNotificationResponse>> GetPeoplePaginatedAsync(GetNotificationPeopleRequest request, CancellationToken cancellationToken);
}
