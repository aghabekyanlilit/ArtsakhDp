using ArtsakhApp.Application.People.Models.Responses;

namespace ArtsakhApp.Application.Notifications.Models.Requests;

public record CreateNotificationByPeopleRequest(string Title, string Body, ICollection<PersonContactInfoResponse> People);

