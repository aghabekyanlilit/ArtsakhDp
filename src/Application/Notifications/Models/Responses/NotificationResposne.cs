namespace ArtsakhApp.Application.Notifications.Models.Responses;

public record NotificationResposne(string Title, string? Body, string SenderId, DateTime Created);
