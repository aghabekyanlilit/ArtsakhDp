using ArtsakhApp.Application.People.Models.Commands.Shared;

namespace ArtsakhApp.Application.People.Models.Commands.Create;
public class PersonBasicCommand
{
    public PersonNameInfo Name { get; set; }
    public bool IsLocalCitizen { get; set; }
    public string SocialCard { get; set; }
    public string Birthdate { get; set; }
}
