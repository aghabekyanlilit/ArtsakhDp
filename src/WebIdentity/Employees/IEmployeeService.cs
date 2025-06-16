using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.WebIdentity.Employees.EmployeePermissions.Models.Queries;
using ArtsakhApp.WebIdentity.Employees.EmployeePermissions.Models.Responses;
using ArtsakhApp.WebIdentity.Employees.Models.Commands;
using ArtsakhApp.WebIdentity.Employees.Models.Responses;

namespace ArtsakhApp.WebIdentity.Employees;

public interface IEmployeeService
{
    Task UpdateEmployeeAsync(UpdateEmployeeCommand dto, CancellationToken cancellationToken);
    Task<List<EmployeePermissionResponse>> GetPermissionsByEmployeeIdAsync(string userId, CancellationToken cancellationToken);
    Task<EmployeeResponse> GetEmployeeByIdAsync(string userId, CancellationToken cancellationToken);
    Task<PaginatedList<UserResponse>> GetEmployeesByDisabledStatusAsync(GetEmployeesByDisabledStatusQuery query, CancellationToken cancellationToken);
    Task DisableUserAsync(string userId, CancellationToken cancellationToken);
    Task RestoreUserAsync(string userId, CancellationToken cancellationToken);
    Task ApproveUserAsync(string userId, CancellationToken cancellationToken);
    Task RejectUserAsync(string userId, CancellationToken cancellationToken);
}
