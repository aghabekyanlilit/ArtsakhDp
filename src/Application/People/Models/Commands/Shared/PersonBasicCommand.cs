using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People.Models.Commands.Shared;
public class PersonBasicCommand
{
    public string Firstname { get; set; }
    public string Lastname { get; set; }
    public string Middlename { get; set; }
    public bool IsLocalCitizen { get; set; }
    public string SocialCard { get; set; }
    public string Birthdate { get; set; }
    public Language Language { get; set; }
}
