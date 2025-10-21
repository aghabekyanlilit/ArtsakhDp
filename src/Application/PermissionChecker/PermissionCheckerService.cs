using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.PermissionChecker;
public class PermissionCheckerService(
    IApplicationDbContext context,
    ICurrentUserService currentUserService) : IPermissionCheckerService
{
    public async Task EnsureHasPermissionAsync(
        InformationType informationType,
        ActionType requiredActionType,
        CancellationToken cancellationToken)
    {
        var userId = currentUserService.Id;
        if (string.IsNullOrEmpty(userId))
            throw new RestApiResponseException("Unauthorized access.");

       if (currentUserService.IsInRole(Roles.SuperAdmin))  
            return;

        var hasPermission = await context.EmployeePermissions
            .AnyAsync(p =>
                p.EmployeeProfile.UserId == userId &&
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
        InformationType informationType,
        ActionType[] allowedActionTypes,
        CancellationToken cancellationToken)
    {
        var userId = currentUserService.Id;
        if (string.IsNullOrEmpty(userId))
            throw new RestApiResponseException("Unauthorized access.");

        if (currentUserService.IsInRole(Roles.SuperAdmin))
            return;

        var hasPermission = await context.EmployeePermissions
            .AnyAsync(p =>
                p.EmployeeProfile.UserId == userId &&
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
    public async Task<bool> HasPermissionAsync(
        InformationType informationType,
        ActionType requiredActionType,
        CancellationToken cancellationToken)
    {
        var userId = currentUserService.Id;
        if (string.IsNullOrEmpty(userId))
            return false;

        if (currentUserService.IsInRole(Roles.SuperAdmin))
            return true;

        return await context.EmployeePermissions
            .AnyAsync(p =>
                p.EmployeeProfile.UserId == userId &&
                p.InformationType == informationType &&
                p.ActionType == requiredActionType,
                cancellationToken);
    }

    public async Task EnsureHasAllPermissionsAsync(
        InformationType informationType,
        ActionType[] requiredActionTypes,
        CancellationToken cancellationToken)
    {
        var userId = currentUserService.Id;
        if (string.IsNullOrEmpty(userId))
            throw new RestApiResponseException("Unauthorized access.");

        if (currentUserService.IsInRole(Roles.SuperAdmin))
            return;

        var userPermissions = await context.EmployeePermissions
            .Where(p => p.EmployeeProfile.UserId == userId && p.InformationType == informationType)
            .Select(p => p.ActionType)
            .ToListAsync(cancellationToken);

        var missingPermissions = requiredActionTypes.Except(userPermissions).ToList();

        if (missingPermissions.Any())
        {
            var actions = string.Join(", ", missingPermissions);
            throw new RestApiResponseException(
                $"Missing required permissions: [{actions}] on {informationType}.");
        }
    }

    public async Task EnsureCanEditAssetAsync(
        Guid? entityPersonId,
        Guid? entityLegalPersonId,
        VerificationStatus verificationStatus,
        InformationType informationType,
        CancellationToken cancellationToken)
    {
        var currentPersonId = currentUserService.PersonId;

        if (currentUserService.IsInRole(Roles.SuperAdmin))
            return;

        if (currentPersonId != null &&
            verificationStatus is VerificationStatus.None or VerificationStatus.Pending or VerificationStatus.Approved &&
            (entityPersonId == currentPersonId || entityLegalPersonId == currentPersonId))
        {
            var ownerVerificationStatus = await context.People
               .Where(p => p.Id == entityPersonId || p.Id == entityLegalPersonId)
               .Select(p => p.VerificationStatus)
               .FirstOrDefaultAsync(cancellationToken);

            if (ownerVerificationStatus == VerificationStatus.Approved)
                return;
        }

        await EnsureHasPermissionAsync(
            informationType,
            ActionType.Edit,
            cancellationToken);
    }

    public async Task EnsureCanAddAssetAsync(
       Guid? ownerPersonId,
       Guid? legalPersonId,
       CancellationToken cancellationToken)
    {
        var currentPersonId = currentUserService.PersonId;

        if (currentUserService.IsCustomer())
        {
            if (legalPersonId.HasValue)
            {
                var legalPersonExists = await context.LegalPeople
                    .AsNoTracking()
                    .AnyAsync(x => x.Id == legalPersonId.Value && x.PersonId == currentPersonId, cancellationToken);

                if (!legalPersonExists)
                    throw new RestApiResponseException("You do not have permission to add assets for this LegalPerson.");
            }

            var personApproved = await context.People
                .AsNoTracking()
                .AnyAsync(x => x.Id == currentPersonId && x.VerificationStatus == VerificationStatus.Approved, cancellationToken);

            if (!personApproved)
                throw new RestApiResponseException("Person is not approved.");
        }
        else
        {
            if (ownerPersonId.HasValue)
            {
                var personExists = await context.People
                    .AsNoTracking()
                    .AnyAsync(x => x.Id == ownerPersonId.Value, cancellationToken);

                if (!personExists)
                    throw new NotFoundException(nameof(Person));
            }

            if (legalPersonId.HasValue)
            {
                var legalPersonExists = await context.LegalPeople
                    .AsNoTracking()
                    .AnyAsync(x => x.Id == legalPersonId.Value, cancellationToken);

                if (!legalPersonExists)
                    throw new NotFoundException(nameof(LegalPerson));
            }
        }
    }

    public async Task EnsureCanViewAssetAsync(Guid assetId, AssetType assetType, CancellationToken cancellationToken)
    {
        if (currentUserService.IsEmployee())
            return;

        var currentPersonId = currentUserService.PersonId;
        if (currentPersonId == null)
            throw new ForbiddenAccessException();

        bool hasAccess = assetType switch
        {
            AssetType.Building => await context.Buildings
                .AsNoTracking()
                .Where(b => b.Id == assetId)
                .Select(b =>
                    b.PersonId == currentPersonId ||
                    (b.LegalPerson != null && b.LegalPerson.PersonId == currentPersonId) ||
                    context.AssetCoOwnerships.Any(co =>
                        co.AssetId == b.Id &&
                        co.AssetType == AssetType.Building &&
                        co.PersonId == currentPersonId))
                .FirstOrDefaultAsync(cancellationToken),

            AssetType.Land => await context.Lands
                .AsNoTracking()
                .Where(l => l.Id == assetId)
                .Select(l =>
                    l.PersonId == currentPersonId ||
                    (l.LegalPerson != null && l.LegalPerson.PersonId == currentPersonId) ||
                    context.AssetCoOwnerships.Any(co =>
                        co.AssetId == l.Id &&
                        co.AssetType == AssetType.Land &&
                        co.PersonId == currentPersonId))
                .FirstOrDefaultAsync(cancellationToken),

            AssetType.MovableProperty => await context.MovableProperties
                .AsNoTracking()
                .Where(mp => mp.Id == assetId)
                .Select(mp =>
                    mp.PersonId == currentPersonId ||
                    (mp.LegalPerson != null && mp.LegalPerson.PersonId == currentPersonId) ||
                    context.AssetCoOwnerships.Any(co =>
                        co.AssetId == mp.Id &&
                        co.AssetType == AssetType.MovableProperty &&
                        co.PersonId == currentPersonId))
                .FirstOrDefaultAsync(cancellationToken),

            AssetType.LegalPerson => await context.LegalPeople
                .AsNoTracking()
                .Where(lp => lp.Id == assetId)
                .Select(lp =>
                    lp.PersonId == currentPersonId ||
                    context.AssetCoOwnerships.Any(co =>
                        co.AssetId == lp.Id &&
                        co.AssetType == AssetType.LegalPerson &&
                        co.PersonId == currentPersonId))
                .FirstOrDefaultAsync(cancellationToken),

            _ => false
        };

        if (!hasAccess)
            throw new ForbiddenAccessException();
    }
}
