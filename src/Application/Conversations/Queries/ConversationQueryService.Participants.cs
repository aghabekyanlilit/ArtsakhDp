using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Conversations.Models.Queries;
using ArtsakhApp.Application.Conversations.Models.Responses;
using ArtsakhApp.Application.FileMetadataEntries.Models.Responses;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Entities.Chatting;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Conversations;

public partial class ConversationQueryService
{
    public async Task<PaginatedList<GroupParticipantResponse>> GetGroupParticipantsAsync(
        GetGroupParticipantsQuery query,
        CancellationToken cancellationToken)
    {
        var currentUserId = currentUserService.Id;
        var isEmployee = currentUserService.IsEmployee();

        var conversation = await context.Conversations
            .AsNoTracking()
            .Select(c => new { c.Id, c.Type })
            .FirstOrDefaultAsync(c => c.Id == query.ConversationId, cancellationToken);

        if (conversation == null) throw new NotFoundException(nameof(Conversation), query.ConversationId);

        var participant = await context.ConversationParticipants
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.ConversationId == query.ConversationId && p.UserId == currentUserId && p.LeftAt == null, cancellationToken);

        var roles = currentUserService.GetUserRoles();
        var isAuthorizedEmployee = roles.Any(r => r == Roles.SuperAdmin || r == Roles.Admin || r == Roles.Coordinator);

        if (conversation.Type != ConversationType.Support)
        {
            if (participant == null && !isAuthorizedEmployee)
            {
                throw new UnauthorizedAccessException();
            }
        }
        else if (!isEmployee && (participant == null))
        {
            throw new UnauthorizedAccessException();
        }

        var langCode = LanguageHelper.ToCode(query.Language);

        var baseQuery = context.ConversationParticipants
            .AsNoTracking()
            .Include(p => p.User)
                .ThenInclude(u => u.EmployeeProfile)
            .Include(p => p.User)
                .ThenInclude(u => u.Person)
                    .ThenInclude(p => p.PersonTranslations)
            .Include(p => p.User)
                .ThenInclude(u => u.ProfilePhoto)
            .Where(p => p.ConversationId == query.ConversationId && p.LeftAt == null)
            .OrderByDescending(p => p.Conversation.CreatedBy == p.UserId)
            .ThenBy(p => p.User.UserName)
            .Select(p => new { User = p.User, IsAdmin = p.Conversation.CreatedBy == p.UserId, ConversationType = p.Conversation.Type });

        var pagedUsers = await baseQuery.PaginatedListAsync(
            query.PageNumber,
            query.PageSize,
            cancellationToken);

        var projectedItems = pagedUsers.Items.Select(item =>
        {
            var user = item.User;
            var isAdmin = item.IsAdmin;
            var isEmployee = currentUserService.IsEmployee();
            var isCustomer = !isEmployee;
            var isSupport = item.ConversationType == ConversationType.Support;

            var fullName = (isCustomer && isSupport && user.EmployeeProfile != null)
                ? null
                : user.EmployeeProfile != null
                    ? $"{user.EmployeeProfile.FirstName} {user.EmployeeProfile.LastName}"
                    : user.Person?.PersonTranslations?
                          .Where(t => t.Language == langCode)
                          .Select(t => $"{t.FirstName} {t.LastName}")
                          .FirstOrDefault()
                      ?? user.Person?.PersonTranslations?
                          .Select(t => $"{t.FirstName} {t.LastName}")
                          .FirstOrDefault()
                      ?? user.UserName
                      ?? "Unknown";

            FileMetadataResponse? profilePhoto = null;
            if (user.ProfilePhoto != null)
            {
                var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
                profilePhoto = new FileMetadataResponse
                {
                    Id = user.ProfilePhoto.Id,
                    Filename = user.ProfilePhoto.Filename,
                    Path = user.ProfilePhoto.Path,
                    FileSize = user.ProfilePhoto.FileSize,
                    Extenstion = user.ProfilePhoto.Extenstion,
                    CopyPath = $"{copyPath}/{user.ProfilePhoto.Path}"
                };
            }

            return new GroupParticipantResponse
            {
                UserId = user.Id,
                FullName = fullName,
                PhoneNumber = user.UserName!,
                ProfilePhoto = profilePhoto,
                IsAdmin = isAdmin
            };
        }).OrderByDescending(m => m.IsAdmin).ThenBy(m => m.FullName).ToList();

        return new PaginatedList<GroupParticipantResponse>(
            projectedItems,
            pagedUsers.TotalCount,
            query.PageNumber,
            query.PageSize);
    }

    public async Task<List<string>> GetParticipantUserIdsAsync(Guid conversationId)
    {
        return await context.Conversations
            .AsNoTracking()
            .Where(c => c.Id == conversationId)
            .SelectMany(c => c.Participants.Where(p => p.LeftAt == null))
            .Select(p => p.UserId)
            .ToListAsync();
    }

    public async Task<PaginatedList<GroupParticipantResponse>> SearchPeopleAsync(
        SearchPeopleQuery query,
        CancellationToken cancellationToken)
    {
        var currentUserId = currentUserService.Id;
        var langCode = LanguageHelper.ToCode(query.Language);
        var search = query.Search?.Trim()?.ToLower() ?? "";

        if (string.IsNullOrEmpty(search))
        {
            return new PaginatedList<GroupParticipantResponse>(new List<GroupParticipantResponse>(), 0, query.PageNumber, query.PageSize);
        }

        var baseQuery = context.Users
            .AsNoTracking()
            .Include(u => u.Person)
                .ThenInclude(p => p.PersonTranslations)
            .Include(u => u.ProfilePhoto)
            .Where(u => u.Id != currentUserId && u.EmployeeProfile == null && (
                (u.UserName != null && (u.UserName.ToLower() == search || u.UserName.ToLower() == "+" + search)) ||
                (u.Email != null && u.Email.ToLower() == search) ||
                u.Person.PersonTranslations.Any(t =>
                    (t.FirstName.Trim().ToLower() + " " + t.LastName.Trim().ToLower()) == search ||
                    (t.LastName.Trim().ToLower() + " " + t.FirstName.Trim().ToLower()) == search)
            ) && u.DisableDate == null && u.Person.MergedToPersonId == null && !context.AspNetUserRoles.Any(ur => ur.UserId == u.Id && context.AspNetRoles.Any(r => r.Id == ur.RoleId && r.Name == Roles.SuperAdmin)));

        var pagedUsers = await baseQuery.PaginatedListAsync(
            query.PageNumber,
            query.PageSize,
            cancellationToken);

        var projectedItems = pagedUsers.Items.Select(user =>
        {
            var fullName =
                user.Person?.PersonTranslations?
                      .Where(t => t.Language == langCode)
                      .Select(t => $"{t.FirstName} {t.LastName} {t.MiddleName}")
                      .FirstOrDefault()
                  ?? user.Person?.PersonTranslations?
                      .Select(t => $"{t.FirstName} {t.LastName} {t.MiddleName}")
                      .FirstOrDefault()
                  ?? user.UserName
                  ?? "Unknown";

            FileMetadataResponse? profilePhoto = null;
            if (user.ProfilePhoto != null)
            {
                var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
                profilePhoto = new FileMetadataResponse
                {
                    Id = user.ProfilePhoto.Id,
                    Filename = user.ProfilePhoto.Filename,
                    Path = user.ProfilePhoto.Path,
                    FileSize = user.ProfilePhoto.FileSize,
                    Extenstion = user.ProfilePhoto.Extenstion,
                    CopyPath = $"{copyPath}/{user.ProfilePhoto.Path}"
                };
            }

            return new GroupParticipantResponse
            {
                UserId = user.Id,
                FullName = fullName,
                PhoneNumber = user.UserName!,
                ProfilePhoto = profilePhoto,
                IsBlockedByMe = context.UserBlocks.Any(ub => ub.BlockerId == currentUserId && ub.BlockedId == user.Id)
            };
        }).OrderBy(m => m.FullName).ToList();

        return new PaginatedList<GroupParticipantResponse>(
            projectedItems,
            pagedUsers.TotalCount,
            query.PageNumber,
            query.PageSize);
    }
}
