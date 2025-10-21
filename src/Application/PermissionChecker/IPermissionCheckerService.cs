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

    Task EnsureCanEditAssetAsync(
        Guid? entityPersonId,
        Guid? entityLegalPersonId,
        VerificationStatus verificationStatus,
        InformationType informationType,
        CancellationToken cancellationToken);

    Task EnsureCanAddAssetAsync(
       Guid? ownerPersonId,
       Guid? legalPersonId,
       CancellationToken cancellationToken);

    Task EnsureCanViewAssetAsync(
        Guid assetId,
        AssetType assetType,
        CancellationToken cancellationToken);
}
