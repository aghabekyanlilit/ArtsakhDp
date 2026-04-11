using ArtsakhApp.Application.FileMetadataEntries.Models.Responses;
using ArtsakhApp.Application.People.Models.Responses;

namespace ArtsakhApp.Application.Conversations.Models.Responses;

public class ChatMessageResponse
{
    public Guid Id { get; set; }
    public string SenderId { get; set; }
    public string? SenderName { get; set; }
    public List<PersonTranslationResponse>? SenderTranslations { get; set; }
    public string Body { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public Guid ConversationId { get; set; }
    public bool IsEmployee { get; set; }
    public bool IsSystemMessage { get; set; }
    public FileMetadataResponse? SenderAvatarPhoto { get; set; }
}

//public enum ChatUserRole
//{
//    Customer = 0,
//    Employee = 1
//}
