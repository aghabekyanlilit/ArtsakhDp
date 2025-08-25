using ArtsakhApp.Domain.Entities;
using ArtsakhApp.WebIdentity.Identity.Registration.Models.Commands;

namespace ArtsakhApp.WebIdentity.Employees.EmployeePermissions;

public interface IEmployeePermissionService
{
    void ValidatePermissions(List<InformationActionPermissionDto> permissions);
    List<EmployeePermission> CreatePermissions(IEnumerable<InformationActionPermissionDto> permissionsDto, Guid employeeProfileId);
}
