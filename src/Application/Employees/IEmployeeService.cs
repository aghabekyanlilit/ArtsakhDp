using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Employees.EmployeePermissions.Models.Queries;
using ArtsakhApp.Application.Employees.EmployeePermissions.Models.Responses;
using ArtsakhApp.Application.Employees.Models.Commands;
using ArtsakhApp.Application.Employees.Models.Responses;

namespace ArtsakhApp.Application.Employees;

public interface IEmployeeService
{
    Task UpdateEmployeeAsync(UpdateEmployeeCommand dto, CancellationToken cancellationToken);
    Task<List<EmployeePermissionResponse>> GetPermissionsByEmployeeIdAsync(string userId, CancellationToken cancellationToken);
    Task<EmployeeResponse> GetEmployeeByIdAsync(string userId, CancellationToken cancellationToken);
    Task<PaginatedList<UserResponse>> GetEmployeesByDisabledStatusAsync(GetEmployeesByDisabledStatusQuery query, CancellationToken cancellationToken);
}
