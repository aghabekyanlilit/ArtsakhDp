using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.PermissionChecker;
public class PermissionCheckerService(
    IApplicationDbContext context) : IPermissionCheckerService
{
    public async Task EnsureHasPermissionAsync(
        string? userId,
        InformationType informationType,
        ActionType requiredActionType,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(userId))
            throw new RestApiResponseException("Unauthorized access.");

        if (await IsSuperAdminAsync(userId, cancellationToken))
            return;

        var hasPermission = await context.EmployeePermissions.AnyAsync(p =>
            p.UserId == userId &&
            p.InformationType == informationType &&
            p.ActionType == requiredActionType,
            cancellationToken);

        if (!hasPermission)
        {
            throw new RestApiResponseException(
                $"Missing permission: {requiredActionType} on {informationType}.");
        }
    }

    public async Task EnsureHasAnyPermissionAsync(
        string? userId,
        InformationType informationType,
        ActionType[] allowedActionTypes,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(userId))
            throw new RestApiResponseException("Unauthorized access.");

        if (await IsSuperAdminAsync(userId, cancellationToken))
            return;

        var hasPermission = await context.EmployeePermissions.AnyAsync(p =>
            p.UserId == userId &&
            p.InformationType == informationType &&
            allowedActionTypes.Contains(p.ActionType),
            cancellationToken);

        if (!hasPermission)
        {
            var actions = string.Join(", ", allowedActionTypes);
            throw new RestApiResponseException(
                $"Missing permission: any of [{actions}] on {informationType}.");
        }
    }

    private async Task<bool> IsSuperAdminAsync(string userId, CancellationToken cancellationToken)
    {
        return await context.AspNetUserRoles
            .AsNoTracking()
            .Where(ur => ur.UserId == userId)
            .Join(
                context.AspNetRoles.AsNoTracking(),
                ur => ur.RoleId,
                r => r.Id,
                (ur, r) => r.Name
            )
            .AnyAsync(roleName => roleName == Roles.SuperAdmin, cancellationToken);
    }
}
