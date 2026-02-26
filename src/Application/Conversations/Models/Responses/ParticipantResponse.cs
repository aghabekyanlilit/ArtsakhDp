using ArtsakhApp.Application.FileMetadataEntries.Models.Responses;

namespace ArtsakhApp.Application.Conversations.Models.Responses;

public class ParticipantResponse
{
    public string UserId { get; set; }
    public string? DisplayName { get; set; } // from User.Person or EmployeeProfile
    public string PhoneNumber { get; set; }
    //public bool IsAdmin { get; set; }
    //public bool IsEmployee { get; set; }
    public DateTimeOffset? LastReadAt { get; set; }
    public FileMetadataResponse? ProfilePhoto { get; set; }
    public UserConversationStatus Status { get; set; }
}

public enum UserConversationStatus
{
    Active = 0,
    Blocked = 1,
    Merged = 2
}
