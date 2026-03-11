using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Notifications.Models.Queries;

public class GetTechnicalNotificationsQuery : PaginatedQuery
{
    public Language Language { get; set; }
    public string? StartDate { get; set; }
    public string? EndDate { get; set; }
}
