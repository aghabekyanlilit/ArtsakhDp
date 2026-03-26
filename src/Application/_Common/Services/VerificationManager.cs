using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Extensions;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.ActionHistories;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.EmailSender;
using ArtsakhApp.Application.Notifications.Interfaces;
using ArtsakhApp.Application.Notifications.Models.Commands;
using ArtsakhApp.Application.PermissionChecker;
using ArtsakhApp.Application.VerificationStatusHistories;
using ArtsakhApp.Domain._Common.Interfaces;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace ArtsakhApp.Application._Common.Services;
public class VerificationManager : IVerificationManager
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IPermissionCheckerService _permissionChecker;
    private readonly IVerificationStatusHistoryService _historyService;
    private readonly IActionHistoryService _actionHistoryService;
    private readonly INotificationCreator _notificationCreator;
    private readonly ILogger<EmailSenderService> _logger;

    public VerificationManager(
        IApplicationDbContext context,
        ICurrentUserService currentUser,
        IPermissionCheckerService permissionChecker,
        IVerificationStatusHistoryService historyService,
        IActionHistoryService actionHistoryService,
        INotificationCreator notificationCreator,
        ILogger<EmailSenderService> logger)
    {
        _context = context;
        _currentUser = currentUser;
        _permissionChecker = permissionChecker;
        _historyService = historyService;
        _actionHistoryService = actionHistoryService;
        _notificationCreator = notificationCreator;
        _logger = logger;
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

        if (entity is Person person && (newStatus == VerificationStatus.Approved || newStatus == VerificationStatus.Rejected))
        {
            await NotifyPersonStatusChangeAsync(person, newStatus, request.Comment, cancellationToken);
        }

        return Result.Success();
    }

    private async Task NotifyPersonStatusChangeAsync(
        Person person,
        VerificationStatus newStatus,
        string? comment,
        CancellationToken cancellationToken)
    {
        var targetPerson = await _context.People
            .Include(p => p.User)
            .Include(p => p.OwnerPerson)
                .ThenInclude(op => op!.User)
            .Include(p => p.RelationshipsTo)
                .ThenInclude(r => r.FromPerson)
                .ThenInclude(fp => fp.User)
            .Include(p => p.PersonTranslations)
            .FirstOrDefaultAsync(p => p.Id == person.Id, cancellationToken);

        if (targetPerson == null) return;

        var recipients = new Dictionary<string, (User User, bool IsSelf, Language? RelationshipLanguage)>();

        // 1. The person themselves
        if (targetPerson.User != null)
        {
            recipients[targetPerson.User.Id] = (targetPerson.User, true, null);
        }

        // 2. The primary OwnerPerson
        if (targetPerson.OwnerPerson?.User != null)
        {
            recipients[targetPerson.OwnerPerson.User.Id] =
                (targetPerson.OwnerPerson.User, false, null);
        }

        // 3. All people in RelationshipsTo (owners/heads)
        if (targetPerson.RelationshipsTo != null)
        {
            foreach (var rel in targetPerson.RelationshipsTo)
            {
                if (rel.FromPerson?.User != null)
                {
                    recipients[rel.FromPerson.User.Id] =
                        (rel.FromPerson.User, false, rel.Language);
                }
            }
        }

        if (recipients.Count == 0) return;

        foreach (var recipient in recipients.Values)
        {
            await SendNotificationToUserAsync(
                targetPerson,
                recipient.User,
                recipient.IsSelf,
                recipient.RelationshipLanguage,
                newStatus,
                comment,
                cancellationToken);
        }
    }

    private async Task SendNotificationToUserAsync(
        Person targetPerson,
        User recipientUser,
        bool isSelf,
        Language? relationshipLanguage,
        VerificationStatus newStatus,
        string? comment,
        CancellationToken cancellationToken)
    {
        var language = !isSelf && relationshipLanguage.HasValue
            ? relationshipLanguage.Value
            : recipientUser.PreferredLanguage;

        var langCode = LanguageHelper.ToCode(language);

        var translation = targetPerson.PersonTranslations
            .FirstOrDefault(t => t.Language == langCode) ?? targetPerson.PersonTranslations.FirstOrDefault();
        
        string? fullName = translation != null 
            ? $"{translation.FirstName} {translation.LastName}" 
            : targetPerson.SocialCard;

        string title, body;

        var isApproved = newStatus == VerificationStatus.Approved;

        var titleMap = isSelf
            ? (isApproved ? NotificationMessage.VerificationApprovedTitle : NotificationMessage.VerificationRejectedTitle)
            : (isApproved ? NotificationMessage.FamilyApprovedTitle : NotificationMessage.FamilyRejectedTitle);

        var bodyMap = isSelf
            ? (isApproved ? NotificationMessage.VerificationApprovedBody : NotificationMessage.VerificationRejectedBody)
            : (isApproved ? NotificationMessage.FamilyApprovedBody : NotificationMessage.FamilyRejectedBody);

        title = NotificationMessageHelper.Get(titleMap, language);

        var template = NotificationMessageHelper.Get(bodyMap, language);

        body = isSelf
            ? (isApproved ? template : string.Format(template, comment ?? string.Empty))
            : (isApproved ? string.Format(template, fullName)
                          : string.Format(template, fullName, comment ?? string.Empty));

        var command = new CreateNotificationForUserCommand(
            recipientUser.Id.ToString(),
            title,
            body,
            new HashSet<NotificationSendingType> 
            { 
                NotificationSendingType.InApp, 
                NotificationSendingType.Email 
            });

        try
        {
            await _notificationCreator.CreateForUserAsync(command, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex,
                "Failed to send notification to user {UserId} for Person {PersonId}",
                recipientUser.Id,
                targetPerson.Id);
        }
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

