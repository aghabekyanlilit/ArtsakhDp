namespace ArtsakhApp.Application.Notifications.Models.Responses;

public class PersonalNotificationResponse
{
    public Guid Id { get; init; }
    public string Title { get; init; } = null!;
    public string? Body { get; init; }
    public string FirstName { get; init; } = null!;
    public string LastName { get; init; }
    public string SocialCard { get; init; }
    public bool IsRead { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public string CreatedByFullName { get; init; }
}
