namespace ArtsakhApp.Application.People.Models.Commands;
public class CreatePersonCommand : PersonDetailsCommand
{
    public bool IsLocalCitizen { get; set; }
    public string SocialCard { get; set; }
}
