using ArtsakhApp.Application.People.Models.Commands.Shared;
using ArtsakhApp.WebIdentity.Identity.Registration.Models.Commands;

namespace ArtsakhApp.WebIdentity.Employees.Models.Commands;

public class UpdateEmployeeCommand : PersonBasicCommand
{
    public string UserId { get; set; }
    public string Email { get; set; }
    public string CountryCode { get; set; }
    public string PhoneNumber { get; set; }
    public string Role { get; set; }
    public List<InformationActionPermissionDto> Permissions { get; set; }
}
