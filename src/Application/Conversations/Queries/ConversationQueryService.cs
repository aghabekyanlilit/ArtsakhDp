using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.Conversations.Models.Responses;
using ArtsakhApp.Application.Conversations.Queries;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.DbContexts;

namespace ArtsakhApp.Application.Conversations;

public partial class ConversationQueryService(
    IApplicationDbContext context,
    ICurrentUserService currentUserService,
    IFileMetadataUrlHelper fileMetadataUrlHelper) : IConversationQueryService
{
    private string LocalizeSystemMessage(string key, string langCode)
    {
        return key switch
        {
            "SYS_MSG_GROUP_CREATED" => langCode == "hy" ? "խումբը ստեղծված է" : "created this group",
            "SYS_MSG_USER_ADDED" => langCode == "hy" ? "ավելացրեց մասնակից" : "added a member",
            _ => key
        };
    }

    private UserConversationStatus GetUserStatus(ArtsakhApp.Domain.Entities.User user)
    {
        if (user.DisableDate.HasValue)
        {
            return UserConversationStatus.Blocked;
        }

        if (user.Person?.MergedToPersonId != null)
        {
            return UserConversationStatus.Merged;
        }

        return UserConversationStatus.Active;
    }
}
