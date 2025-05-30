using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.WebIdentity.Identity.Users.Responses;

public class EmployeePermissionResponse
{
    public InformationType InformationType { get; set; }
    public ActionType ActionType { get; set; }
}
