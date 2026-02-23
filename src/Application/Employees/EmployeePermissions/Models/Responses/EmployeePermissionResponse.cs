using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Employees.EmployeePermissions.Models.Responses;

public class EmployeePermissionResponse
{
    public InformationType InformationType { get; set; }
    public List<ActionType> ActionTypes { get; set; }
}
