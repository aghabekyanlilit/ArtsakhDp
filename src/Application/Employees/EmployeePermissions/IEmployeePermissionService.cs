using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Application.Identity.Registration.Models.Commands;

namespace ArtsakhApp.Application.Employees.EmployeePermissions;

public interface IEmployeePermissionService
{
    void ValidatePermissions(List<InformationActionPermissionDto> permissions);
    List<EmployeePermission> CreatePermissions(IEnumerable<InformationActionPermissionDto> permissionsDto, Guid employeeProfileId);
}
