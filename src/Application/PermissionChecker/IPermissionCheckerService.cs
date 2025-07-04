using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.PermissionChecker;
public interface IPermissionCheckerService
{
    Task EnsureHasPermissionAsync(
       string? userId,
       InformationType informationType,
       ActionType requiredActionType,
       CancellationToken cancellationToken);

    Task EnsureHasAnyPermissionAsync(
        string? userId,
        InformationType informationType,
        ActionType[] allowedActionTypes,
        CancellationToken cancellationToken);
}
