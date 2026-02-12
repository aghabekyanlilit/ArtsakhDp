using ArtsakhApp.Application.Conversations.Models.Commands;
using ArtsakhApp.Application.Conversations.Models.Responses;
using ArtsakhApp.Domain.Entities.Chatting;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Conversations;

public partial class ConversationService
{
    public async Task<ChatMessageResponse> SendMessageAsync(
       SendMessageCommand command,
       CancellationToken cancellationToken)
    {
        var senderId = currentUserService.Id!;
        var isEmployee = currentUserService.IsEmployee();

        Conversation conversation;

        if (command.ConversationId != null)
        {
            conversation = await LoadConversationAsync(command.ConversationId.Value, cancellationToken);
        }
        else
        {
            if (isEmployee && string.IsNullOrEmpty(command.RecipientId))
                throw new InvalidOperationException("Employee must specify recipient");

            var participants = new List<ConversationParticipant>();

            if (isEmployee)
            {
                participants.AddRange(new[]
                {
                    new ConversationParticipant
                    {
                        UserId = command.RecipientId!,
                        LastReadAt = null
                    },
                    new ConversationParticipant
                    {
                        UserId = senderId,
                        LastReadAt = DateTimeOffset.UtcNow
                    }
                });
            }
            else
            {
                participants.Add(new ConversationParticipant
                {
                    UserId = senderId,
                    LastReadAt = DateTimeOffset.UtcNow
                });
            }

            conversation = new Conversation
            {
                Type = ConversationType.Support,
                CreatedAt = DateTimeOffset.UtcNow,
                Participants = participants
            };

            context.Conversations.Add(conversation);
            await context.SaveChangesAsync(cancellationToken);

            await actionHistoryService.CreateAsync(
                entityId: conversation.Id,
                entityType: EntityType.Conversation,
                eventType: HistoryEventType.Created,
                targetDisplayName: $"Support conversation created",
                cancellationToken: cancellationToken
            );
        }

        var message = new ChatMessage
        {
            ConversationId = conversation.Id,
            SenderId = senderId,
            Body = command.Body,
            CreatedAt = DateTimeOffset.UtcNow
        };

        context.ChatMessages.Add(message);
        await context.SaveChangesAsync(cancellationToken);

        conversation = await LoadConversationAsync(conversation.Id, cancellationToken);

        await NotifyParticipants(conversation, message, cancellationToken);

        return new ChatMessageResponse
        {
            Id = message.Id,
            SenderId = message.SenderId,
            Body = message.Body,
            CreatedAt = message.CreatedAt,
            ConversationId = conversation.Id,
            IsEmployee = isEmployee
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
}
