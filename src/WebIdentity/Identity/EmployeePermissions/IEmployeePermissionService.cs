using ArtsakhApp.Domain.Entities;
using ArtsakhApp.WebIdentity.Identity.Registration.Models;

namespace ArtsakhApp.WebIdentity.Identity.EmployeePermissions;

public interface IEmployeePermissionService
{
    void ValidatePermissions(List<InformationActionPermissionDto> permissions);
    List<EmployeePermission> CreatePermissions(IEnumerable<InformationActionPermissionDto> permissionsDto, string userId);
}
