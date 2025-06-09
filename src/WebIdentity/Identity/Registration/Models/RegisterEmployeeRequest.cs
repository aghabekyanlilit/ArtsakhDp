using ArtsakhApp.Application.Identity.Registration.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.WebIdentity.Identity.Registration.Models;

public class RegisterEmployeeRequest : RegistrationRequest
{
    public string Role { set; get; }
    public List<InformationActionPermissionDto> Permissions { get; set; }
}

public class InformationActionPermissionDto
{
    public InformationType InformationType { get; set; }
    public List<ActionType> ActionTypes { get; set; }
}
