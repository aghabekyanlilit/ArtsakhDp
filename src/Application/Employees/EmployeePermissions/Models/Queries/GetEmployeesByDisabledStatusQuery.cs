using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Employees.EmployeePermissions.Models.Queries;

public class GetEmployeesByDisabledStatusQuery : PaginatedQuery
{
    public bool IsDisabled { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? MiddleName { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Email { get; set; }
    public List<string>? Roles { get; set; }
    public Language Language { get; set; } 
}
