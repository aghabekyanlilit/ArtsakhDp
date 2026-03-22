using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Notifications.Models.Responses;

public class PersonalNotificationResponse
{
    public Guid Id { get; init; }
    public string Title { get; init; } = null!;
    public string? Body { get; init; }
    public string FullName { get; set; }
    public string? SocialCard { get; init; }
    public bool IsRead { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public string CreatedByFullName { get; init; }
    public string UserId { get; init; }
    public IEnumerable<NotificationSendingType> SendingTypes { get; init; }
    public string? Email { get; init; }
    public string? PhoneNumber { get; init; }
}
