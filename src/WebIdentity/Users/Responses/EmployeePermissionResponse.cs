using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.WebIdentity.Users.Responses;

public class EmployeePermissionResponse
{
    public InformationType InformationType { get; set; }
    public List<ActionType> ActionTypes { get; set; }
}
