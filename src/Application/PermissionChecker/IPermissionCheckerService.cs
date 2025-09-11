using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.PermissionChecker;
public interface IPermissionCheckerService
{
    Task EnsureHasPermissionAsync(
       InformationType informationType,
       ActionType requiredActionType,
       CancellationToken cancellationToken);

    Task EnsureHasAnyPermissionAsync(
        InformationType informationType,
        ActionType[] allowedActionTypes,
        CancellationToken cancellationToken);

    Task<bool> HasPermissionAsync(
        InformationType informationType,
        ActionType requiredActionType,
        CancellationToken cancellationToken);

    Task EnsureHasAllPermissionsAsync(
       InformationType informationType,
       ActionType[] requiredActionTypes,
       CancellationToken cancellationToken);
}
