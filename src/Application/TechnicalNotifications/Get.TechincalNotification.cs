using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Extensions;
using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.TechnicalNotifications.Models.Requests;
using ArtsakhApp.Application.TechnicalNotifications.Models.Responses;
using ArtsakhApp.Domain.Entities.Chatting;

namespace ArtsakhApp.Application.TechnicalNotifications;

public partial class TechnicalNotificationService
{
    public async Task<TechnicalNotificationResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var notification = await GetEntityByIdAsync(id, cancellationToken);

        return new TechnicalNotificationResponse(
            notification.Id,
            notification.Title,
            notification.Body,
            notification.CreatedBy,
            notification.Created,
            notification.SendingTypes.ToNotificationSendingTypeEnum()
        );
    }

    public async Task<PaginatedList<TechnicalNotificationResponse>> GetPaginatedAsync(
        GetPaginatedTechnicalNotificationRequest request,
        CancellationToken cancellationToken)
        => await context.TechnicalNotifications
            .AsNoTracking()
            .OrderByDescending(t => t.Created)
            .Select(t =>
                new TechnicalNotificationResponse(
                    t.Id,
                    t.Title,
                    t.Body,
                    t.CreatedBy,
                    t.Created,
                    t.SendingTypes.ToNotificationSendingTypeEnum()))
            .PaginatedListAsync(request.PageNumber, request.PageSize, cancellationToken);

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
