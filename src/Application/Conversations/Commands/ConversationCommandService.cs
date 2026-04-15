using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application._Common.Services;
using ArtsakhApp.Application.ActionHistories;
using ArtsakhApp.Application.Conversations.Commands;
using ArtsakhApp.Application.Conversations.Models.Commands;
using ArtsakhApp.Application.Conversations.Models.Responses;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.FileMetadataEntries;
using ArtsakhApp.Application.FileMetadataEntries.Models.Responses;
using ArtsakhApp.Application.People.Models.Responses;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Entities.Chatting;
using ArtsakhApp.Domain.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace ArtsakhApp.Application.Conversations;

public partial class ConversationCommandService(
    IApplicationDbContext context,
    ICurrentUserService currentUserService,
    IHubContext<HubService> hubContext,
    IFileMetadataUrlHelper fileMetadataUrlHelper,
    IFileMetadataService fileMetadataService,
    IActionHistoryService actionHistoryService) : IConversationCommandService
{
    private static readonly JsonSerializerOptions _jsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public async Task<Result<ChatMessageResponse>> SendMessageAsync(
       SendMessageCommand command,
       CancellationToken cancellationToken)
    {
        var senderId = currentUserService.Id!;
        var isEmployee = currentUserService.IsEmployee();
        Conversation? conversation;

        if (command.ConversationId.HasValue)
        {
            conversation = await context.Conversations
                .Include(c => c.Participants)
                .FirstOrDefaultAsync(c => c.Id == command.ConversationId.Value, cancellationToken)
                ?? throw new NotFoundException(nameof(Conversation), command.ConversationId.Value);

            if (conversation.Type != ConversationType.Support)
            {
                var participant = conversation.Participants.FirstOrDefault(p => p.UserId == senderId);
                if (participant == null || participant.LeftAt.HasValue)
                {
                    throw new UnauthorizedAccessException("You are not an active participant of this group/chat.");
                }
            }

            if (conversation.Status == ConversationStatus.Blocked && !isEmployee)
            {
                return Result<ChatMessageResponse>.Failure(new ResultError("Chat.Blocked", "This chat is blocked by administration."));
            }

            if (conversation.Type == ConversationType.Direct)
            {
                var otherParticipant = conversation.Participants.FirstOrDefault(p => p.UserId != senderId);
                if (otherParticipant != null)
                {
                    var isBlocked = await context.UserBlocks
                        .AnyAsync(ub => 
                            (ub.BlockerId == senderId && ub.BlockedId == otherParticipant.UserId) ||
                            (ub.BlockerId == otherParticipant.UserId && ub.BlockedId == senderId), cancellationToken);

                    if (isBlocked)
                    {
                        return Result<ChatMessageResponse>.Failure(AppErrors.ChatErrors.RecipientBlockedSender);
                    }
                }
            }

            if (conversation.Type == ConversationType.Direct && !isEmployee)
            {
                var otherParticipantId = conversation.Participants.FirstOrDefault(p => p.UserId != senderId)?.UserId;
                if (otherParticipantId != null)
                {
                    var otherIsEmployee = await context.Users.AnyAsync(u => u.Id == otherParticipantId && u.EmployeeProfile != null, cancellationToken);
                    if (otherIsEmployee)
                    {
                        return Result<ChatMessageResponse>.Failure(AppErrors.ChatErrors.DirectChatWithEmployeeNotAllowed);
                    }
                }
            }
        }
        else
        {
            var recipientId = command.RecipientId;
            var type = (string.IsNullOrEmpty(recipientId) || isEmployee) 
                ? ConversationType.Support 
                : ConversationType.Direct;

            if (!string.IsNullOrEmpty(recipientId))
            {
                var isBlocked = await context.UserBlocks
                    .AnyAsync(ub => 
                        (ub.BlockerId == senderId && ub.BlockedId == recipientId) ||
                        (ub.BlockerId == recipientId && ub.BlockedId == senderId), cancellationToken);

                if (isBlocked)
                {
                    return Result<ChatMessageResponse>.Failure(AppErrors.ChatErrors.RecipientBlockedSender);
                }

                if (!isEmployee)
                {
                    var recipientIsEmployee = await context.Users.AnyAsync(u => u.Id == recipientId && u.EmployeeProfile != null, cancellationToken);
                    if (recipientIsEmployee)
                    {
                        return Result<ChatMessageResponse>.Failure(AppErrors.ChatErrors.DirectChatWithEmployeeNotAllowed);
                    }
                }
            }

            if (type == ConversationType.Support)
            {
                conversation = await GetExistingSupportChat(senderId, recipientId, isEmployee, cancellationToken);

                if (string.IsNullOrEmpty(recipientId))
                {
                    if (isEmployee)
                    {
                        return Result<ChatMessageResponse>.Failure(AppErrors.ChatErrors.ConversationIdOrRecipientIdRequired);
                    }

                    if (conversation != null)
                    {
                        return Result<ChatMessageResponse>.Failure(AppErrors.ChatErrors.SupportChatAlreadyExists);
                    }
                }
            }
            else
            {
                conversation = await GetExistingDirectChat(senderId, recipientId, cancellationToken);
            }

            if (conversation == null)
            {
                conversation = CreateNewConversation(type, senderId, recipientId);
                context.Conversations.Add(conversation);
                await context.SaveChangesAsync(cancellationToken);
            }
            else if (isEmployee && type == ConversationType.Support)
            {
                // If an employee joins an existing support chat, ensure they are added as a participant
                if (!conversation.Participants.Any(p => p.UserId == senderId))
                {
                    conversation.Participants.Add(new ConversationParticipant
                    {
                        UserId = senderId,
                        LastReadAt = DateTimeOffset.UtcNow
                    });
                    await context.SaveChangesAsync(cancellationToken);
                }
            }
        }

        var message = new ChatMessage
        {
            ConversationId = conversation.Id,
            SenderId = senderId,
            Body = command.Body,
            CreatedAt = DateTimeOffset.UtcNow,
            IsSystemMessage = false
        };

        context.ChatMessages.Add(message);

        var senderParticipant = conversation.Participants.FirstOrDefault(p => p.UserId == senderId);

        if (senderParticipant != null)
        {
            senderParticipant.LastReadAt = message.CreatedAt;
        }

        await context.SaveChangesAsync(cancellationToken);

        var loadedConversation = await LoadConversationAsync(conversation.Id, cancellationToken);
        await NotifyParticipants(loadedConversation, message, cancellationToken);

        var senderData = await context.Users
            .AsNoTracking()
            .Where(u => u.Id == senderId)
            .Select(u => new
            {
                u.UserName,
                Name = u.EmployeeProfile != null ? u.EmployeeProfile.FirstName + " " + u.EmployeeProfile.LastName : null,
                Translations = u.Person != null ? u.Person.PersonTranslations.Select(t => new
                {
                    t.FirstName,
                    t.LastName,
                    t.MiddleName,
                    t.Language
                }).ToList() : null,
                Avatar = u.ProfilePhoto != null ? new
                {
                    u.ProfilePhoto.Id,
                    u.ProfilePhoto.Filename,
                    u.ProfilePhoto.Path,
                    u.ProfilePhoto.Extenstion,
                    u.ProfilePhoto.FileSize
                } : null
            })
            .FirstOrDefaultAsync(cancellationToken);

        var translations = senderData?.Translations?
            .Select(t => new PersonTranslationResponse
            {
                FirstName = t.FirstName,
                LastName = t.LastName,
                MiddleName = t.MiddleName,
                Language = LanguageHelper.FromCode(t.Language)
            }).ToList();

        return Result<ChatMessageResponse>.Success(new ChatMessageResponse
        {
            Id = message.Id,
            SenderId = message.SenderId,
            SenderName = senderData?.Name ?? senderData?.UserName ?? "Unknown",
            SenderTranslations = translations,
            Body = message.Body,
            ConversationId = conversation.Id,
            IsEmployee = isEmployee,
            SenderAvatarPhoto = (conversation.Type == ConversationType.Group && senderData?.Avatar != null)
                ? new FileMetadataResponse
                {
                    Id = senderData.Avatar.Id,
                    Filename = senderData.Avatar.Filename,
                    Path = senderData.Avatar.Path,
                    Extenstion = senderData.Avatar.Extenstion,
                    FileSize = senderData.Avatar.FileSize,
                    CopyPath = $"{fileMetadataUrlHelper.GetFileMetadataCopyPath()}/{senderData.Avatar.Path}"
                }
                : null
        });
    }

    private async Task<Conversation?> GetExistingDirectChat(string senderId, string? recipientId, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(recipientId)) return null;

        return await context.Conversations
            .Include(c => c.Participants)
            .FirstOrDefaultAsync(c =>
                c.Type == ConversationType.Direct &&
                c.Participants.Any(p => p.UserId == senderId) &&
                c.Participants.Any(p => p.UserId == recipientId), ct);
    }

    private async Task<Conversation?> GetExistingSupportChat(string senderId, string? recipientId, bool isEmployee, CancellationToken ct)
    {
        var targetCustomerId = isEmployee ? recipientId : senderId;
        if (string.IsNullOrEmpty(targetCustomerId)) return null;

        return await context.Conversations
            .Include(c => c.Participants)
            .FirstOrDefaultAsync(c =>
                c.Type == ConversationType.Support &&
                c.Participants.Any(p => p.UserId == targetCustomerId), ct);
    }

    private static Conversation CreateNewConversation(ConversationType type, string senderId, string? recipientId)
    {
        var participants = new List<ConversationParticipant>
        {
            new() { UserId = senderId, LastReadAt = DateTimeOffset.UtcNow }
        };

        if (!string.IsNullOrEmpty(recipientId))
        {
            participants.Add(new() { UserId = recipientId, LastReadAt = null });
        }

        return new Conversation
        {
            Type = type,
            CreatedAt = DateTimeOffset.UtcNow,
            Participants = participants
        };
    }

    public async Task MarkAsReadAsync(MarkAsReadCommand command, CancellationToken cancellationToken)
    {
        var currentUserId = currentUserService.Id!;
        var currentUser = await context.Users
            .FirstOrDefaultAsync(u => u.Id == currentUserId, cancellationToken);

        if (currentUser == null)
            throw new UnauthorizedAccessException();

        var participant = await context.ConversationParticipants
            .FirstOrDefaultAsync(p => p.ConversationId == command.ConversationId && p.UserId == currentUserId, cancellationToken);

        if (participant == null)
        {
            var isEmployeeOrAdmin = currentUserService.IsEmployee();
            if (!isEmployeeOrAdmin)
                throw new UnauthorizedAccessException();

            var conversationType = await context.Conversations
                .Where(c => c.Id == command.ConversationId)
                .Select(c => c.Type)
                .FirstOrDefaultAsync(cancellationToken);

            if (conversationType != ConversationType.Support)
                throw new UnauthorizedAccessException();

            participant = new ConversationParticipant
            {
                ConversationId = command.ConversationId,
                UserId = currentUserId,
                LastReadAt = DateTime.UtcNow
            };
            context.ConversationParticipants.Add(participant);
        }
        else
        {
            participant.LastReadAt = DateTime.UtcNow;
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<Guid> CreateGroupConversationAsync(
        CreateGroupConversationCommand command,
        CancellationToken ct)
    {
        var senderId = currentUserService.Id!;

        Guid? groupPhotoId = null;
        if (command.GroupPhoto != null)
        {
            var metaCmd = fileMetadataService.PrepareFileMetadataEntriesRequests(new List<IFormFile> { command.GroupPhoto }).First();
            groupPhotoId = await fileMetadataService.CreateFileMetadataEntryAsync(metaCmd, ct);
            await fileMetadataService.ConfirmFileMetadataEntryAsync(groupPhotoId.Value, ct);
        }

        var conversation = new Conversation
        {
            Id = Guid.NewGuid(),
            Type = ConversationType.Group,
            Name = command.Name,
            GroupPhotoId = groupPhotoId,
            CreatedAt = DateTimeOffset.UtcNow,
            Participants = new List<ConversationParticipant>()
        };

        var allParticipantIds = command.ParticipantUserIds
            .Append(senderId)
            .Distinct()
            .ToList();

        var invalidUsers = await context.Users
            .Where(u => allParticipantIds.Contains(u.Id))
            .Select(u => new
            {
                u.Id,
                IsDisabled = u.DisableDate != null,
                IsMerged = u.Person.MergedToPersonId != null,
                IsEmployee = u.EmployeeProfile != null || context.AspNetUserRoles.Any(ur => ur.UserId == u.Id && context.AspNetRoles.Any(r => r.Id == ur.RoleId && r.Name == Roles.SuperAdmin))
            })
            .Where(x => x.IsDisabled || x.IsMerged || x.IsEmployee)
            .ToListAsync(ct);

        if (invalidUsers.Any())
        {
            if (invalidUsers.Any(x => x.IsDisabled))
                throw new InvalidOperationException(AppErrors.ChatErrors.DisabledUserCannotBeAdded.Message);
            
            if (invalidUsers.Any(x => x.IsMerged))
                throw new InvalidOperationException(AppErrors.ChatErrors.MergedUserCannotBeAdded.Message);

            if (invalidUsers.Any(x => x.IsEmployee))
                throw new InvalidOperationException(AppErrors.ChatErrors.EmployeeCannotBeAddedToGroup.Message);
        }

        foreach (var userId in allParticipantIds)
        {
            conversation.Participants.Add(new ConversationParticipant
            {
                UserId = userId,
                LastReadAt = userId == senderId ? DateTimeOffset.UtcNow : null
            });
        }

        context.Conversations.Add(conversation);

        var senderName = await GetUserNameAsync(senderId, ct);
        var systemMessage = new ChatMessage
        {
            ConversationId = conversation.Id,
            SenderId = senderId,
            IsSystemMessage = true,
            Body = JsonSerializer.Serialize(new { key = "SYS_MSG_GROUP_CREATED", @params = new { senderId } }, _jsonOptions),
            CreatedAt = DateTimeOffset.UtcNow
        };
        context.ChatMessages.Add(systemMessage);

        await context.SaveChangesAsync(ct);

        var loadedConversation = await LoadConversationAsync(conversation.Id, ct);

        await NotifyParticipants(loadedConversation, systemMessage, ct);

        return conversation.Id;
    }

    public async Task AddParticipantsToGroupAsync(
        AddGroupParticipantsCommand command,
        CancellationToken ct)
    {
        var senderId = currentUserService.Id!;

        var conversation = await context.Conversations
            .Include(c => c.Participants)
            .FirstOrDefaultAsync(c => c.Id == command.ConversationId && c.Type == ConversationType.Group, ct);

        if (conversation == null)
            throw new Exception("Group conversation not found.");

        if (conversation.CreatedBy != senderId)
            throw new UnauthorizedAccessException("Only the group owner can add participants.");

        var activeUserIds = conversation.Participants
            .Where(p => p.LeftAt == null)
            .Select(p => p.UserId)
            .ToList();
            
        var newUserIds = command.UserIds.Except(activeUserIds).ToList();

        if (!newUserIds.Any()) return;

        var invalidUsers = await context.Users
            .Where(u => newUserIds.Contains(u.Id))
            .Select(u => new
            {
                u.Id,
                IsDisabled = u.DisableDate != null,
                IsMerged = u.Person.MergedToPersonId != null,
                IsEmployee = u.EmployeeProfile != null || context.AspNetUserRoles.Any(ur => ur.UserId == u.Id && context.AspNetRoles.Any(r => r.Id == ur.RoleId && r.Name == Roles.SuperAdmin))
            })
            .Where(x => x.IsDisabled || x.IsMerged || x.IsEmployee)
            .ToListAsync(ct);

        if (invalidUsers.Any())
        {
            if (invalidUsers.Any(x => x.IsDisabled))
                throw new InvalidOperationException(AppErrors.ChatErrors.DisabledUserCannotBeAdded.Message);
            
            if (invalidUsers.Any(x => x.IsMerged))
                throw new InvalidOperationException(AppErrors.ChatErrors.MergedUserCannotBeAdded.Message);

            if (invalidUsers.Any(x => x.IsEmployee))
                throw new InvalidOperationException(AppErrors.ChatErrors.EmployeeCannotBeAddedToGroup.Message);
        }

        foreach (var userId in newUserIds)
        {
            var alreadyExisted = conversation.Participants.FirstOrDefault(p => p.UserId == userId);
            if (alreadyExisted != null)
            {
                alreadyExisted.LeftAt = null;
                alreadyExisted.JoinedAt = DateTimeOffset.UtcNow;
                alreadyExisted.LastReadAt = null;
            }
            else
            {
                context.ConversationParticipants.Add(new ConversationParticipant
                {
                    ConversationId = conversation.Id,
                    UserId = userId,
                    LastReadAt = null
                });
            }
        }

        var senderName = await GetUserNameAsync(senderId, ct);
        var targetNames = new List<string>();
        foreach (var userId in newUserIds)
        {
            targetNames.Add(await GetUserNameAsync(userId, ct));
        }
        var targetName = string.Join(", ", targetNames);

        var loadedConversation = await LoadConversationAsync(conversation.Id, ct);
        foreach (var userId in newUserIds)
        {
            var systemMessage = new ChatMessage
            {
                ConversationId = conversation.Id,
                SenderId = senderId,
                IsSystemMessage = true,
                Body = JsonSerializer.Serialize(new { key = "SYS_MSG_USER_ADDED", @params = new { senderId, targetId = userId } }, _jsonOptions),
                CreatedAt = DateTimeOffset.UtcNow
            };
            context.ChatMessages.Add(systemMessage);
            await context.SaveChangesAsync(ct);
            await NotifyParticipants(loadedConversation, systemMessage, ct);
        }
    }

    public async Task UpdateGroupConversationAsync(
        UpdateGroupConversationCommand command,
        CancellationToken ct)
    {
        var senderId = currentUserService.Id!;

        var conversation = await context.Conversations
            .FirstOrDefaultAsync(c => c.Id == command.ConversationId && c.Type == ConversationType.Group, ct);

        if (conversation == null)
            throw new Exception("Group conversation not found.");

        if (conversation.CreatedBy != senderId)
            throw new UnauthorizedAccessException("Only the group owner can update the group.");

        var senderName = await GetUserNameAsync(senderId, ct);
        if (!string.IsNullOrEmpty(command.Name) && conversation.Name != command.Name)
        {
            conversation.Name = command.Name;
            var systemMessage = new ChatMessage
            {
                ConversationId = conversation.Id,
                SenderId = senderId,
                IsSystemMessage = true,
                Body = JsonSerializer.Serialize(new { key = "SYS_MSG_GROUP_NAME_CHANGED", @params = new { senderId, newName = command.Name } }, _jsonOptions),
                CreatedAt = DateTimeOffset.UtcNow
            };
            context.ChatMessages.Add(systemMessage);
            await context.SaveChangesAsync(ct);
            var loadedConversation = await LoadConversationAsync(conversation.Id, ct);
            await NotifyParticipants(loadedConversation, systemMessage, ct);
        }

        if (command.GroupPhoto != null)
        {
            if (conversation.GroupPhotoId.HasValue)
            {
                await fileMetadataService.DeleteFileMetadataAsync(conversation.GroupPhotoId.Value, ct);
            }

            var metaCmd = fileMetadataService.PrepareFileMetadataEntriesRequests(new List<IFormFile> { command.GroupPhoto }).First();
            var groupPhotoId = await fileMetadataService.CreateFileMetadataEntryAsync(metaCmd, ct);
            await fileMetadataService.ConfirmFileMetadataEntryAsync(groupPhotoId, ct);
            conversation.GroupPhotoId = groupPhotoId;

            var systemMessage = new ChatMessage
            {
                ConversationId = conversation.Id,
                SenderId = senderId,
                IsSystemMessage = true,
                Body = JsonSerializer.Serialize(new { key = "SYS_MSG_GROUP_PHOTO_UPDATED", @params = new { senderId } }, _jsonOptions),
                CreatedAt = DateTimeOffset.UtcNow
            };
            context.ChatMessages.Add(systemMessage);
            await context.SaveChangesAsync(ct);
            var loadedConversation = await LoadConversationAsync(conversation.Id, ct);
            await NotifyParticipants(loadedConversation, systemMessage, ct);
        }
    }

    public async Task DeleteGroupPhotoAsync(
        DeleteGroupPhotoCommand command,
        CancellationToken ct)
    {
        var senderId = currentUserService.Id!;

        var conversation = await context.Conversations
            .FirstOrDefaultAsync(c => c.Id == command.ConversationId && c.Type == ConversationType.Group, ct);

        if (conversation == null)
            throw new Exception("Group conversation not found.");

        if (conversation.CreatedBy != senderId)
            throw new UnauthorizedAccessException("Only the group owner can delete the group photo.");

        if (conversation.GroupPhotoId.HasValue)
        {
            await fileMetadataService.DeleteFileMetadataAsync(conversation.GroupPhotoId.Value, ct);
            conversation.GroupPhotoId = null;

            var systemMessage = new ChatMessage
            {
                ConversationId = conversation.Id,
                SenderId = senderId,
                IsSystemMessage = true,
                Body = JsonSerializer.Serialize(new { key = "SYS_MSG_GROUP_PHOTO_REMOVED", @params = new { senderId } }, _jsonOptions),
                CreatedAt = DateTimeOffset.UtcNow
            };
            context.ChatMessages.Add(systemMessage);
            await context.SaveChangesAsync(ct);
            var loadedConversation = await LoadConversationAsync(conversation.Id, ct);
            await NotifyParticipants(loadedConversation, systemMessage, ct);
        }
    }

    public async Task RemoveGroupParticipantAsync(
        RemoveGroupParticipantCommand command,
        CancellationToken ct)
    {
        var senderId = currentUserService.Id!;

        var conversation = await context.Conversations
            .Include(c => c.Participants)
            .FirstOrDefaultAsync(c => c.Id == command.ConversationId && c.Type == ConversationType.Group, ct);

        if (conversation == null)
            throw new Exception("Group conversation not found.");

        if (conversation.CreatedBy != senderId)
            throw new UnauthorizedAccessException("Only the group owner can remove participants.");

        if (command.UserId == conversation.CreatedBy)
            throw new Exception("The group owner cannot be removed from the group.");

        var participantToRemove = conversation.Participants.FirstOrDefault(p => p.UserId == command.UserId);
        
        if (participantToRemove == null)
            throw new Exception("User is not a participant of this group.");

        if (participantToRemove.LeftAt != null) return;
        
        var removalTime = DateTimeOffset.UtcNow;
        participantToRemove.LeftAt = removalTime;

        var senderName = await GetUserNameAsync(senderId, ct);
        var targetName = await GetUserNameAsync(command.UserId, ct);

        var systemMessage = new ChatMessage
        {
            ConversationId = conversation.Id,
            SenderId = senderId,
            IsSystemMessage = true,
            Body = JsonSerializer.Serialize(new { key = "SYS_MSG_USER_REMOVED", @params = new { senderId, targetId = command.UserId } }, _jsonOptions),
            CreatedAt = removalTime
        };

        context.ChatMessages.Add(systemMessage);
        await context.SaveChangesAsync(ct);

        var loadedConversation = await LoadConversationAsync(conversation.Id, ct);
        await NotifyParticipants(loadedConversation, systemMessage, ct);
    }

    public async Task LeaveGroupConversationAsync(
        LeaveGroupConversationCommand command,
        CancellationToken ct)
    {
        var senderId = currentUserService.Id!;

        var conversation = await context.Conversations
            .Include(c => c.Participants)
            .FirstOrDefaultAsync(c => c.Id == command.ConversationId && c.Type == ConversationType.Group, ct);

        if (conversation == null)
            throw new Exception("Group conversation not found.");

        if (conversation.CreatedBy == senderId)
            throw new Exception("The group owner cannot leave the group.");

        var participantToRemove = conversation.Participants.FirstOrDefault(p => p.UserId == senderId);
        
        if (participantToRemove == null) return;

        var leaveTime = DateTimeOffset.UtcNow;
        var wasAlreadyRemoved = participantToRemove.LeftAt != null;
        context.ConversationParticipants.Remove(participantToRemove);

        if (!wasAlreadyRemoved)
        {
            var senderName = await GetUserNameAsync(senderId, ct);

            var systemMessage = new ChatMessage
            {
                ConversationId = conversation.Id,
                SenderId = senderId,
                IsSystemMessage = true,
                Body = JsonSerializer.Serialize(new { key = "SYS_MSG_USER_LEFT", @params = new { senderId } }, _jsonOptions),
                CreatedAt = leaveTime
            };

            context.ChatMessages.Add(systemMessage);
            await context.SaveChangesAsync(ct);

            var loadedConversation = await LoadConversationAsync(conversation.Id, ct);
            await NotifyParticipants(loadedConversation, systemMessage, ct);
        }
        else
        {
            await context.SaveChangesAsync(ct);
        }
    }

    public async Task BlockUserAsync(BlockUserCommand command, CancellationToken ct)
    {
        var currentUserId = currentUserService.Id!;

        if (currentUserId == command.UserId)
            throw new InvalidOperationException("You cannot block yourself.");

        var blockExists = await context.UserBlocks
            .AnyAsync(ub => ub.BlockerId == currentUserId && ub.BlockedId == command.UserId, ct);

        if (!blockExists)
            context.UserBlocks.Add(new UserBlock { BlockerId = currentUserId, BlockedId = command.UserId });

        await context.SaveChangesAsync(ct);
    }

    public async Task UnblockUserAsync(UnblockUserCommand command, CancellationToken ct)
    {
        var currentUserId = currentUserService.Id!;

        var block = await context.UserBlocks
            .FirstOrDefaultAsync(ub => ub.BlockerId == currentUserId && ub.BlockedId == command.UserId, ct);

        if (block != null)
        {
            context.UserBlocks.Remove(block);
            await context.SaveChangesAsync(ct);
        }
    }

    public async Task DeleteConversationAsync(
        DeleteConversationCommand command,
        CancellationToken ct)
    {
        var senderId = currentUserService.Id!;

        var conversation = await context.Conversations
            .Include(c => c.Participants)
            .Include(c => c.Messages)
            .FirstOrDefaultAsync(c => c.Id == command.ConversationId, ct);

        if (conversation == null)
            throw new Exception("Conversation not found.");

        var senderParticipant = conversation.Participants.FirstOrDefault(p => p.UserId == senderId);

        if (senderParticipant == null)
            throw new UnauthorizedAccessException("You are not a participant of this conversation.");

        if (conversation.Type == ConversationType.Group)
        {
            if (conversation.CreatedBy != senderId)
            {
                if (senderParticipant.LeftAt != null)
                {
                    context.ConversationParticipants.Remove(senderParticipant);
                    await context.SaveChangesAsync(ct);
                    return;
                }
                throw new UnauthorizedAccessException("Only the group admin can delete the group.");
            }
        }
        else if (conversation.Type != ConversationType.Direct)
        {
             throw new UnauthorizedAccessException("Cannot delete this conversation type.");
        }

        if (conversation.GroupPhotoId.HasValue)
        {
            await fileMetadataService.DeleteFileMetadataAsync(conversation.GroupPhotoId.Value, ct);
        }

        var participantIds = conversation.Participants.Select(p => p.UserId).ToList();
        var conversationId = conversation.Id;
        var conversationType = conversation.Type;

        context.Conversations.Remove(conversation);
        await context.SaveChangesAsync(ct);

        List<string> employeeIds = new();
        if (conversationType == ConversationType.Support)
        {
            employeeIds = await (
                from u in context.Users
                join ur in context.AspNetUserRoles on u.Id equals ur.UserId
                join r in context.AspNetRoles on ur.RoleId equals r.Id
                where u.EmployeeProfile != null || r.Name == Roles.SuperAdmin
                select u.Id
            ).Distinct().ToListAsync(ct);
        }

        var targetIds = participantIds
            .Concat(employeeIds)
            .Distinct()
            .ToList();

        await hubContext.Clients.Users(targetIds)
            .SendAsync("ReceiveConversationDeleted", conversationId, ct);
    }

    public async Task BlockGroupChatAsync(BlockGroupChatCommand command, CancellationToken ct)
    {
        var currentUserId = currentUserService.Id!;

        var conversation = await context.Conversations
            .Include(c => c.Participants)
            .FirstOrDefaultAsync(c => c.Id == command.ConversationId && c.Type == ConversationType.Group, ct)
            ?? throw new NotFoundException(nameof(Conversation), command.ConversationId);

        if (conversation.Status == ConversationStatus.Blocked) return;

        conversation.Status = ConversationStatus.Blocked;
        conversation.BlockedBy = Guid.Parse(currentUserId);
        conversation.BlockedAt = DateTimeOffset.UtcNow;

        await actionHistoryService.CreateAsync(
            conversation.Id,
            EntityType.Conversation,
            HistoryEventType.Blocked,
            null,
            conversation.Name,
            ct);

        await context.SaveChangesAsync(ct);

        var participantIds = conversation.Participants.Where(p => p.LeftAt == null).Select(p => p.UserId).ToList();
        await hubContext.Clients.Users(participantIds).SendAsync("ReceiveGroupBlocked", conversation.Id, ct);
    }

    public async Task UnblockGroupChatAsync(UnblockGroupChatCommand command, CancellationToken ct)
    {
        var currentUserId = currentUserService.Id!;

        var conversation = await context.Conversations
            .Include(c => c.Participants)
            .FirstOrDefaultAsync(c => c.Id == command.ConversationId && c.Type == ConversationType.Group, ct)
            ?? throw new NotFoundException(nameof(Conversation), command.ConversationId);

        if (conversation.Status != ConversationStatus.Blocked) return;

        conversation.Status = ConversationStatus.Active;
        conversation.BlockedBy = null;
        conversation.BlockedAt = null;

        await actionHistoryService.CreateAsync(
            conversation.Id,
            EntityType.Conversation,
            HistoryEventType.Unblocked,
            null,
            conversation.Name,
            ct);

        await context.SaveChangesAsync(ct);

        var participantIds = conversation.Participants.Where(p => p.LeftAt == null).Select(p => p.UserId).ToList();
        await hubContext.Clients.Users(participantIds).SendAsync("ReceiveGroupUnblocked", conversation.Id, ct);
    }

    private async Task<string> GetUserNameAsync(string userId, CancellationToken ct)
    {
        var user = await context.Users
            .AsNoTracking()
            .Include(u => u.EmployeeProfile)
            .Include(u => u.Person.PersonTranslations)
            .FirstOrDefaultAsync(u => u.Id == userId, ct);

        if (user == null) return "Unknown";

        if (user.EmployeeProfile != null)
            return $"{user.EmployeeProfile.FirstName} {user.EmployeeProfile.LastName}";

        if (user.Person?.PersonTranslations != null && user.Person.PersonTranslations.Any())
        {
            // Try to find any name, or use the first translation
            var translation = user.Person.PersonTranslations.FirstOrDefault(t => t.Language == "hy") 
                           ?? user.Person.PersonTranslations.FirstOrDefault(t => t.Language == "en")
                           ?? user.Person.PersonTranslations.First();
            
            return $"{translation.FirstName} {translation.LastName}";
        }

        return user.UserName ?? "Unknown";
    }
}
