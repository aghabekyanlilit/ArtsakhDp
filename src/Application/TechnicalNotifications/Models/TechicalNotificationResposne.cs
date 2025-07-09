namespace ArtsakhApp.Application.TechnicalNotifications.Models;

public class TechicalNotificationResposne
{
    public string Title { set; get; }
    public string Body { set; get; }
    public string SenderId { set; get; }
    public DateTime Created { get; set; }
}
