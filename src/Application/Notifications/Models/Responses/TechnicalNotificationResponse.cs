namespace ArtsakhApp.Application.Notifications.Models.Responses;

public class TechnicalNotificationResponse
{
    public Guid Id { get; set; }
    public string Title { get; set; } = null!;
    public string? Body { get; set; }
    public DateTimeOffset Created { get; set; }
    public bool IsRead { get; set; }
}
