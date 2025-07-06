using ArtsakhApp.Domain.Entities;

namespace ArtsakhApp.Domain._Common;

public class BaseNotification : BaseEntity
{
    public string Title { set; get; }
    public string? Body { set; get; }
    
    public string SenderId { set; get; }
    public User Sender { set; get; }
    public DateTime Created { get; set; }
}
