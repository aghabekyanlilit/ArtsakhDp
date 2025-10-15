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
            verificationStatus is VerificationStatus.None or VerificationStatus.Pending &&
            (entityPersonId == currentPersonId || entityLegalPersonId == currentPersonId))
        {
            return;
        }

        await EnsureHasPermissionAsync(
            informationType,
            ActionType.Edit,
            cancellationToken);
    }

    public async Task EnsureCanAddAssetAsync(
        Guid? legalPersonId,
        CancellationToken cancellationToken)
    {
        var currentPersonId = currentUserService.PersonId;

        if (currentUserService.IsInRole(Roles.SuperAdmin))
            return;

        if (legalPersonId.HasValue)
        {
            var legalPerson = await context.LegalPeople
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == legalPersonId.Value, cancellationToken)
                ?? throw new NotFoundException(nameof(LegalPerson));

            if (legalPerson.VerificationStatus != VerificationStatus.Approved)
                throw new RestApiResponseException("LegalPerson is not approved.");

            if (legalPerson.PersonId != currentPersonId)
                throw new RestApiResponseException("You do not have permission to add assets for this LegalPerson.");
        }
        else
        {
            var personExists = await context.People
                .AsNoTracking()
                .AnyAsync(x => x.Id == currentPersonId && x.VerificationStatus == VerificationStatus.Approved, cancellationToken);

            if (!personExists)
                throw new RestApiResponseException("Person is not approved.");
        }
    }
}
