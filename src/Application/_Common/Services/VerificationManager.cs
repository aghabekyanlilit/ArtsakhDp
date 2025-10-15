using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Extensions;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.PermissionChecker;
using ArtsakhApp.Application.VerificationStatusHistories;
using ArtsakhApp.Domain._Common.Interfaces;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application._Common.Services;
public class VerificationManager : IVerificationManager
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IPermissionCheckerService _permissionChecker;
    private readonly IVerificationStatusHistoryService _historyService;

    public VerificationManager(
        IApplicationDbContext context,
        ICurrentUserService currentUser,
        IPermissionCheckerService permissionChecker,
        IVerificationStatusHistoryService historyService)
    {
        _context = context;
        _currentUser = currentUser;
        _permissionChecker = permissionChecker;
        _historyService = historyService;
    }

    public async Task<Result> ChangeStatusAsync<TEntity>(
        ChangeVerificationStatusCommand request,
        InformationType infoType,
        VerificationEntityType verificationType,
        CancellationToken cancellationToken)
        where TEntity : class, IVerifiableEntity
    {
        var dbSet = _context.Set<TEntity>();

        var entity = await dbSet
            .FirstOrDefaultAsync(e => e.Id == request.EntityId, cancellationToken)
            ?? throw new NotFoundException(typeof(TEntity).Name, request.EntityId);

        var oldStatus = entity.VerificationStatus;
        var newStatus = request.NewStatus;

        bool isAdminOrCoordinator = _currentUser.IsInRole(Roles.Admin)
            || _currentUser.IsInRole(Roles.Coordinator)
            || _currentUser.IsInRole(Roles.SuperAdmin);

        if (!_currentUser.IsInRole(Roles.SuperAdmin))
        {
            bool requiresPermissionCheck = true;

            if (isAdminOrCoordinator &&
                (oldStatus == VerificationStatus.Approved || oldStatus == VerificationStatus.Rejected) &&
                (int)newStatus < (int)oldStatus)
            {
                requiresPermissionCheck = false;
            }

            if (requiresPermissionCheck)
            {
                if (newStatus == VerificationStatus.Rejected)
                {
                    if (oldStatus == VerificationStatus.Pending)
                        throw new RestApiResponseException("You cannot reject directly from Pending status.");

                    await _permissionChecker.EnsureHasAllPermissionsAsync(
                        infoType,
                        new[] { oldStatus.ToRequiredActionType(), ActionType.Reject },
                        cancellationToken);
                }
                else
                {
                    var requiredActionType = oldStatus.GetRequiredActionType(newStatus);
                    await _permissionChecker.EnsureHasPermissionAsync(infoType, requiredActionType, cancellationToken);
                }
            }
        }
        else
        {
            if (oldStatus == VerificationStatus.None || newStatus == VerificationStatus.None)
            {
                throw new InvalidOperationException("Cannot set status to None or change from None.");
            }
        }

        VerificationStatusHelper.ValidateStatusTransition(oldStatus, newStatus, isAdminOrCoordinator);

        await _historyService.LogStatusChangeAsync(
            entity.Id,
            verificationType,
            oldStatus,
            newStatus,
            request.Comment,
            cancellationToken);

        entity.VerificationStatus = newStatus;
        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

