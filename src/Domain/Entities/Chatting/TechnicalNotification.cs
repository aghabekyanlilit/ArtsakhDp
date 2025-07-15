using ArtsakhApp.Domain._Common;

namespace ArtsakhApp.Domain.Entities.Chatting;

public class TechnicalNotification(string title, string senderId, string? body = null)
    : BaseNotification(title, senderId, body)
{
}
