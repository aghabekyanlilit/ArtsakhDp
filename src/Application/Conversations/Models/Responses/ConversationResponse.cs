using ArtsakhApp.Application.FileMetadataEntries.Models.Responses;
using ArtsakhApp.Application.People.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Conversations.Models.Responses;

public class ConversationResponse
{
    public Guid Id { get; set; }
    public ConversationType Type { get; set; }
    public string? DisplayName { get; set; } // from User.Person or EmployeeProfile or Group.Name
    public List<PersonTranslationResponse>? DisplayNameTranslations { get; set; }
    public FileMetadataResponse? GroupPhoto { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public ParticipantResponse? Participant { get; set; }
    public ChatMessageResponse? LastMessage { get; set; }
    public int UnreadMessagesCount { get; set; }
    public bool IsGroupAdmin { get; set; }
    public bool IsLeft { get; set; }
    public bool IsBlocked { get; set; }
}
