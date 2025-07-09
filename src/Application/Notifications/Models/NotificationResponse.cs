namespace ArtsakhApp.Application.Notifications.Models;

public class NotificationResponse
{
    public string Title { set; get; }
    public string Body { set; get; }
    public string SenderId { set; get; }
    public DateTime Created { get; set; }
}
