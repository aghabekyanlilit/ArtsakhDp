
using ArtsakhApp.Application.Notifications.Models.Commands;

namespace ArtsakhApp.Application.Notifications.Interfaces;

public interface INotificationCreator
{
    Task<Guid> CreateByFilterAsync(CreateNotificationByFilterCommand request, CancellationToken cancellationToken);

    Task<Guid> CreateByUsersAsync(CreateNotificationByUsersCommand request, CancellationToken cancellationToken);

    Task<Guid> CreateForUserAsync(CreateNotificationForUserCommand command, CancellationToken cancellationToken);

    Task<Guid> CreateTechnicalAsync(CreateTechnicalNotificationCommand command, CancellationToken cancellationToken);
}
