using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.WebIdentity.Employees.EmployeePermissions.Models.Queries;

public class GetEmployeesByDisabledStatusQuery : PaginatedQuery
{
    public bool IsDisabled { get; set; }
    public string? Firstname { get; set; }
    public string? Lastname { get; set; }
    public string? Middlename { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Email { get; set; }
    public List<string>? Roles { get; set; }
    public Language Language { get; set; } 
}
