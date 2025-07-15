using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.TechnicalNotifications.Interfaces;
using ArtsakhApp.Domain.Entities.Chatting;

namespace ArtsakhApp.Application.TechnicalNotifications;

public partial class TechnicalNotificationService(IApplicationDbContext context, ICurrentUserService currentUserService) : ITechnicalNotificationService
{
    private async Task<TechnicalNotification> GetEntityByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var notification = await context.TechnicalNotifications
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

        if (notification == null)
        {
            throw new NotFoundException(nameof(TechnicalNotification), id);
        }
        
        return notification;
    }
}

