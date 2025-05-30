using ArtsakhApp.Application.People.Models;
using ArtsakhApp.WebIdentity.Identity.Registration.Models;

namespace ArtsakhApp.WebIdentity.Identity.Users.Models;

public class UpdateEmployeeRequest : PersonBasicRequest
{
    public string UserId { get; set; }
    public string Email { get; set; }
    public string PhoneNumber { get; set; }
    public string Role { get; set; }
    public List<InformationActionPermissionDto> Permissions { get; set; }
}
