using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People.Models.Commands.Shared;
public class PersonBasicCommand
{
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string MiddleName { get; set; }
    public bool IsLocalCitizen { get; set; }
    public string SocialCard { get; set; }
    public string Birthdate { get; set; }
    public Language Language { get; set; }
}


