using ArtsakhApp.Application.People.Models.Commands.Shared;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.WebIdentity.Identity.Registration.Models.Commands;

public class RegisterEmployeeCommand
{
    public PersonNameInfo Name { get; set; }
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
