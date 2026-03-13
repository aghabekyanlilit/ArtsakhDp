using ArtsakhApp.Application.FileMetadataEntries.Models.Responses;

namespace ArtsakhApp.Application.Conversations.Models.Responses;

public class GroupParticipantResponse
{
    public string UserId { get; set; }
    public string? FullName { get; set; }
    public string PhoneNumber { get; set; }
    public FileMetadataResponse? ProfilePhoto { get; set; }
    public bool IsBlockedByMe { get; set; }
    public bool IsAdmin { get; set; }
}
