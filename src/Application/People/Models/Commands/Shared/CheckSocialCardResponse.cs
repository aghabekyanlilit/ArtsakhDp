namespace ArtsakhApp.Application.People.Models.Commands.Shared;

public class CheckSocialCardResponse
{
    public Guid? PersonId { get; set; }
    public bool HasUser { get; set; }
}
