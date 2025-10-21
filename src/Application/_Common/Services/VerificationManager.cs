using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Extensions;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.ActionHistories;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.PermissionChecker;
using ArtsakhApp.Application.VerificationStatusHistories;
using ArtsakhApp.Domain._Common.Interfaces;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application._Common.Services;
public class VerificationManager : IVerificationManager
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IPermissionCheckerService _permissionChecker;
    private readonly IVerificationStatusHistoryService _historyService;
    private readonly IActionHistoryService _actionHistoryService;

    public VerificationManager(
        IApplicationDbContext context,
        ICurrentUserService currentUser,
        IPermissionCheckerService permissionChecker,
        IVerificationStatusHistoryService historyService,
        IActionHistoryService actionHistoryService)
    {
        _context = context;
        _currentUser = currentUser;
        _permissionChecker = permissionChecker;
        _historyService = historyService;
        _actionHistoryService = actionHistoryService;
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

        await EnsurePermissionCheckAsync(oldStatus, newStatus, infoType, isAdminOrCoordinator, cancellationToken);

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

        var targetDisplayName = GetTargetDisplayName(entity);

        await _actionHistoryService.CreateAsync(
            entityId: entity.Id,
            entityType: verificationType.ToEntityType(),
            eventType: newStatus.ToHistoryEventType(),
            targetDisplayName: targetDisplayName,
            comment: request.Comment,
            cancellationToken: cancellationToken
        );

        return Result.Success();
    }

    private async Task EnsurePermissionCheckAsync(
        VerificationStatus oldStatus,
        VerificationStatus newStatus,
        InformationType infoType,
        bool isAdminOrCoordinator,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsInRole(Roles.SuperAdmin))
        {
            bool requiresPermission = !(isAdminOrCoordinator &&
                (oldStatus == VerificationStatus.Approved || oldStatus == VerificationStatus.Rejected) &&
                (int)newStatus < (int)oldStatus);

            if (requiresPermission)
            {
                if (newStatus == VerificationStatus.Rejected)
                {
                    if (oldStatus == VerificationStatus.Pending)
                        throw new RestApiResponseException("Cannot reject directly from Pending status.");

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
                throw new InvalidOperationException("Cannot set status to None or change from None.");
        }
    }

    private string? GetTargetDisplayName<TEntity>(TEntity entity) where TEntity : class
    {
        return entity switch
        {
            Building b => b.Code,
            Land l => l.Code,
            MovableProperty mp => mp.Code,
            LegalPerson lp => lp.Code,
            Person p => p.SocialCard,
            _ => entity.GetType().Name + " " + (entity as IVerifiableEntity)?.Id
        };
    }
}

