using ArtsakhApp.Application.Employees.EmployeePermissions;
﻿using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Identity.Registration.Models.Commands;

namespace ArtsakhApp.Infrastructure.Employees.EmployeePermissions;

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

            foreach (var action in permission.ActionTypes)
            {
                if (!allowedActions.Contains(action))
                {
                    throw new RestApiResponseException(
                        $"Action '{action}' is not allowed for '{permission.InformationType}'");
                }
            }
        }
    }

    public List<EmployeePermission> CreatePermissions(IEnumerable<InformationActionPermissionDto> permissionsDto, Guid employeeProfileId)
    {
        return [.. permissionsDto
            .SelectMany(p => p.ActionTypes.Select(action => new EmployeePermission
            {
                EmployeeProfileId = employeeProfileId,
                InformationType = p.InformationType,
                ActionType = action
            }))];
    }
}
