using ArtsakhApp.Application.People.Models.Queries;

namespace ArtsakhApp.Application.Notifications.Models.Requests;

public record CreateNotificationByFilterRequest(string Title, string Body, GetPeopleForNotificationQuery Query);
