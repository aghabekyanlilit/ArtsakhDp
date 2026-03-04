using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Notifications.Models.Queries;

public class GetUserNotificationsForUserQuery : PaginatedQuery
{
    public Language Language { get; set; }
    public string? UserId { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? MiddleName { get; set; }
    public string? SocialCard { get; set; }
    public bool? IsRead { get; set; }
    public string? FromCreated { get; set; }
    public string? ToCreated { get; set; }    
}
