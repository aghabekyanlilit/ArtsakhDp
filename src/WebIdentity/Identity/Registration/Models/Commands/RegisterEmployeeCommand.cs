using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.WebIdentity.Identity.Registration.Models.Commands;

public class RegisterEmployeeCommand
{
    public Language PreferredLanguage { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string MiddleName { get; set; }
    public string Email { get; set; }
    public string Password { get; set; }
    public string CountryCode { get; set; }
    public string PhoneNumber { get; set; }
    public string Role { set; get; }
    public List<InformationActionPermissionDto> Permissions { get; set; }
}

public class InformationActionPermissionDto
{
    public InformationType InformationType { get; set; }
    public List<ActionType> ActionTypes { get; set; }
}
