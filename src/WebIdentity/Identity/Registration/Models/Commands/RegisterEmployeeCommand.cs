using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.WebIdentity.Identity.Registration.Models.Commands;

public class RegisterEmployeeCommand : RegistrationCommand
{
    public string Role { set; get; }
    public List<InformationActionPermissionDto> Permissions { get; set; }
}

public class InformationActionPermissionDto
{
    public InformationType InformationType { get; set; }
    public List<ActionType> ActionTypes { get; set; }
}
