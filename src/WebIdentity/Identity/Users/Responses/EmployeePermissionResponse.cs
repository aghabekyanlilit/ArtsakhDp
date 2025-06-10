using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.WebIdentity.Identity.Users.Responses;

public class EmployeePermissionResponse
{
    public InformationType InformationType { get; set; }
    public List<ActionType> ActionTypes { get; set; }
}
