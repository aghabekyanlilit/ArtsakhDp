namespace ArtsakhApp.Application.People.Models;
public class CreatePersonRequest : PersonDetailsRequest
{
    public bool IsLocalCitizen { get; set; }
    public string SocialCard { get; set; }
}
