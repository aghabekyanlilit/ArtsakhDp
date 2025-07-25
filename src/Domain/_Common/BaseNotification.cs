using ArtsakhApp.Domain.Entities;

namespace ArtsakhApp.Domain._Common;

public class BaseNotification(string title, string? body = null) : BaseAuditableEntity
{
    public string Title { set; get; } = title;
    public string? Body { set; get; } = body;
    public ISet<string> SendingTypes { get; set; } = new HashSet<string>();
}
