using ArtsakhApp.Application.People.Models.Commands.Shared;
using ArtsakhApp.WebIdentity.Identity.Registration.Models.Commands;

namespace ArtsakhApp.WebIdentity.Employees.Models.Commands;

public class UpdateEmployeeCommand 
{
    public string UserId { get; set; }
    public PersonNameInfo Name { get; set; }
    public string Email { get; set; }
    public string CountryCode { get; set; }
    public string PhoneNumber { get; set; }
    public string Role { set; get; }
    public List<InformationActionPermissionDto> Permissions { get; set; }
}
