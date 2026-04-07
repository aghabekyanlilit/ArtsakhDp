using ArtsakhApp.Domain.Entities.Chatting;

namespace ArtsakhApp.Application.Conversations;

public partial class ConversationCommandService
{
    private async Task<Conversation> LoadConversationAsync(
       Guid conversationId,
       CancellationToken ct)
    {
        return await context.Conversations
            .Include(c => c.Participants)
                .ThenInclude(p => p.User)
                    .ThenInclude(u => u.Person)
                        .ThenInclude(p => p.PersonTranslations)
            .Include(c => c.Participants)
                .ThenInclude(p => p.User)
                    .ThenInclude(u => u.EmployeeProfile)
            .Include(c => c.Participants)
                .ThenInclude(p => p.User)
                    .ThenInclude(u => u.ProfilePhoto)
            .Include(c => c.GroupPhoto)
            .FirstOrDefaultAsync(c => c.Id == conversationId, ct)
            ?? throw new Exception("Conversation not found");
    }

    //private string ResolveUserDisplayName(User user, string langCode)
    //{
    //    if (user.EmployeeProfile != null)
    //        return $"{user.EmployeeProfile.FirstName} {user.EmployeeProfile.LastName}";

    //    return user.Person?.PersonTranslations
    //               .Where(t => t.Language == langCode)
    //               .Select(t => $"{t.FirstName} {t.LastName}")
    //               .FirstOrDefault()
    //           ?? user.Person?.PersonTranslations
    //               .Select(t => $"{t.FirstName} {t.LastName}")
    //               .FirstOrDefault()
    //           ?? user.UserName
    //           ?? "Unknown";
    //}

    //private FileMetadataResponse? BuildProfilePhoto(User user)
    //{
    //    if (user.ProfilePhoto == null) return null;

    //    var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
    //    return new FileMetadataResponse
    //    {
    //        Id = user.ProfilePhoto.Id,
    //        Filename = user.ProfilePhoto.Filename,
    //        Path = user.ProfilePhoto.Path,
    //        FileSize = user.ProfilePhoto.FileSize,
    //        Extenstion = user.ProfilePhoto.Extenstion,
    //        CopyPath = $"{copyPath}/{user.ProfilePhoto.Path}"
    //    };
    //}

    //private int CalculateUnread(IEnumerable<ChatMessage> messages, string currentUserId, DateTimeOffset? lastReadAt)
    //{
    //    if (lastReadAt == null) return 0;

    //    return messages.Count(m =>
    //        m.SenderId != currentUserId && m.CreatedAt > lastReadAt);
    //}
}
