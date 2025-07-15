using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.TechnicalNotifications.Models.Requests;
using ArtsakhApp.Application.TechnicalNotifications.Models.Responses;

namespace ArtsakhApp.Application.TechnicalNotifications;

public partial class TechnicalNotificationService
{
    public async Task<PaginatedList<TechnicalNotificationResposne>> GetPaginatedAsync(
        GetPaginatedTechnicalNotificationRequest request,
        CancellationToken cancellationToken)
        => await context.TechnicalNotifications
            .AsNoTracking()
            .OrderByDescending(t => t.Created)
            .Select(t => new TechnicalNotificationResposne(t.Id, t.Title, t.Body, t.CreatedBy, t.Created))
            .PaginatedListAsync(request.PageNumber, request.PageSize, cancellationToken);
}
