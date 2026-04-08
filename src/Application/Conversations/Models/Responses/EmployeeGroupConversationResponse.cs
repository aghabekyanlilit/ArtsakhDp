using ArtsakhApp.Application.Conversations.Models.Responses;
using ArtsakhApp.Application.FileMetadataEntries.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Conversations.Models.Responses;

public class EmployeeGroupConversationResponse
{
    public Guid Id { get; set; }
    public string? Name { get; set; }
    public FileMetadataResponse? GroupPhoto { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public bool IsBlocked { get; set; }
    public ConversationStatus Status { get; set; }
    public int MembersCount { get; set; }
}
