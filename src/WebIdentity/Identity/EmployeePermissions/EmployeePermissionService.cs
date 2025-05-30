using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.WebIdentity._Common.Models;
using ArtsakhApp.WebIdentity.Identity.Registration.Models;

namespace ArtsakhApp.WebIdentity.Identity.EmployeePermissions;

public class EmployeePermissionService : IEmployeePermissionService
{
    public void ValidatePermissions(List<InformationActionPermissionDto> permissions)
    {
        foreach (var permission in permissions)
        {
            if (!PermissionRules.AllowedPermissions.TryGetValue(permission.InformationType, out var allowedActions))
            {
                throw new RestApiResponseException($"Invalid InformationType: {permission.InformationType}");
            }

            if (!allowedActions.Contains(permission.ActionType))
            {
                throw new RestApiResponseException(
                    $"Action '{permission.ActionType}' is not allowed for '{permission.InformationType}'");
            }
        }
    }

    public List<EmployeePermission> CreatePermissions(IEnumerable<InformationActionPermissionDto> permissionsDto, string userId)
    {
        return permissionsDto.Select(p => new EmployeePermission
        {
            UserId = userId,
            InformationType = p.InformationType,
            ActionType = p.ActionType
        }).ToList();
    }
}
