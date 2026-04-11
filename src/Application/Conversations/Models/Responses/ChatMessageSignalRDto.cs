using ArtsakhApp.Application.FileMetadataEntries.Models.Responses;
using ArtsakhApp.Application.People.Models.Responses;

namespace ArtsakhApp.Application.Conversations.Models.Responses;

public sealed record ChatMessageSignalRDto
{
    public Guid Id { get; init; }
    public Guid ConversationId { get; init; }
    public string SenderId { get; init; } = default!;
    public string SenderName { get; init; } = default!;
    public List<PersonTranslationResponse>? SenderTranslations { get; init; }
    public string Body { get; init; } = default!;
    public DateTimeOffset CreatedAt { get; init; }
    public bool IsEmployee { get; init; }
    public bool IsSystemMessage { get; init; }
    public FileMetadataResponse? SenderAvatarPhoto { get; init; }
}
