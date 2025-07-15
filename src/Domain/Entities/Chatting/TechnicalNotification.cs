using ArtsakhApp.Domain._Common;

namespace ArtsakhApp.Domain.Entities.Chatting;

public class TechnicalNotification(string title, string? body = null) : BaseNotification(title, body);
