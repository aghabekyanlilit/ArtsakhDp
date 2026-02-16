namespace ArtsakhApp.Domain.Entities.Chatting;

public class NotificationTranslation
{
    public Guid Id { get; set; }
    public Guid NotificationId { get; set; }
    public Notification Notification { get; set; } 

    public Language Language { get; set; }  
    public string Title { get; set; } 
    public string? Body { get; set; }
}
