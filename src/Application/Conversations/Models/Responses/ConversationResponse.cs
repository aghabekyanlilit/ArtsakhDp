using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Conversations.Models.Responses;

public class ConversationResponse
{
    public Guid Id { get; set; }
    public ConversationType Type { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public ParticipantResponse? Participant { get; set; }
    public ChatMessageResponse? LastMessage { get; set; }
    public int UnreadMessagesCount { get; set; }
}
