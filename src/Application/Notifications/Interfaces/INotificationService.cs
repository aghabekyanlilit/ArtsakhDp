using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Notifications.Models.Requests;
using ArtsakhApp.Application.Notifications.Models.Responses;
using ArtsakhApp.Application.People.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Notifications.Interfaces;

public interface INotificationService
{
    Task<Guid> CreateByFilterAsync(CreateNotificationByFilterRequest request, CancellationToken cancellationToken);

    Task<Guid> CreateByUsersAsync(CreateNotificationByUsersRequest request, CancellationToken cancellationToken);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken);

    Task<PaginatedList<NotificationResponse>> GetPaginatedAsync(GetPaginatedNotificationRequest request,
        CancellationToken cancellationToken);
    
    Task<PaginatedList<PersonForNotificationResponse>> GetPeoplePaginatedAsync(GetNotificationPeopleRequest request,
        CancellationToken cancellationToken);

    Task<NotificationResponse> GetByIdAsync(Guid id, Language language, CancellationToken cancellationToken);

    Task UpdateAsync(Guid id, UpdateNotificationRequest request, CancellationToken cancellationToken);
}
