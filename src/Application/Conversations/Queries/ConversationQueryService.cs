using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.Conversations.Models.Responses;
using ArtsakhApp.Application.People.Models.Responses;
using ArtsakhApp.Application.Conversations.Queries;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Domain.Entities;
using System.Text.Json;

namespace ArtsakhApp.Application.Conversations;

public partial class ConversationQueryService(
    IApplicationDbContext context,
    ICurrentUserService currentUserService,
    IFileMetadataUrlHelper fileMetadataUrlHelper) : IConversationQueryService
{
    private async Task HydrateSystemMessagesAsync(IEnumerable<ChatMessageResponse> messages, string langCode, bool isCustomer, CancellationToken ct)
    {
        if (messages == null) return;
        var systemMessages = messages.Where(m => m.IsSystemMessage && !string.IsNullOrEmpty(m.Body)).ToList();
        if (!systemMessages.Any()) return;

        var userIds = new HashSet<string>();
        var conversationIds = systemMessages.Select(m => m.ConversationId).Distinct().ToList();
        var supportConversationIds = await context.Conversations
            .AsNoTracking()
            .Where(c => conversationIds.Contains(c.Id) && c.Type == Domain.Enums.ConversationType.Support)
            .Select(c => c.Id)
            .ToHashSetAsync(ct);

        foreach (var msg in systemMessages)
        {
            if (!string.IsNullOrEmpty(msg.SenderId)) userIds.Add(msg.SenderId);
            try
            {
                using var doc = JsonDocument.Parse(msg.Body);
                if (doc.RootElement.TryGetProperty("params", out var paramsElem))
                {
                    foreach (var prop in paramsElem.EnumerateObject())
                    {
                        if (prop.Name.EndsWith("Id", StringComparison.OrdinalIgnoreCase) && prop.Value.ValueKind == JsonValueKind.String)
                        {
                            userIds.Add(prop.Value.GetString()!);
                        }
                    }
                }
            }
            catch { }
        }

        if (!userIds.Any()) return;

        var userNamesData = await context.Users
            .AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .Select(u => new
            {
                u.Id,
                u.UserName,
                IsEmployee = u.EmployeeProfile != null,
                EmployeeName = u.EmployeeProfile != null ? u.EmployeeProfile.FirstName + " " + u.EmployeeProfile.LastName : null,
                Translations = u.Person != null ? u.Person.PersonTranslations.Select(t => new
                {
                    t.FirstName,
                    t.LastName,
                    t.MiddleName,
                    t.Language
                }).ToList() : null
            })
            .ToListAsync(ct);

        var userNames = userNamesData.ToDictionary(u => u.Id, u =>
        {
            var translations = u.Translations?.Select(t => new PersonTranslationResponse
            {
                FirstName = t.FirstName,
                LastName = t.LastName,
                MiddleName = t.MiddleName,
                Language = LanguageHelper.FromCode(t.Language)
            }).ToList();

            return new
            {
                Name = u.EmployeeName ?? (translations != null && translations.Any() ? translations.First().FirstName + " " + translations.First().LastName : u.UserName ?? "Unknown"),
                u.IsEmployee,
                Translations = translations
            };
        });

        var deserializeOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var serializeOptions = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

        foreach (var msg in systemMessages)
        {
            try
            {
                var data = JsonSerializer.Deserialize<Dictionary<string, object>>(msg.Body, deserializeOptions);
                if (data == null) continue;

                // Normalize keys to find "params" regardless of case
                var paramsKey = data.Keys.FirstOrDefault(k => k.Equals("params", StringComparison.OrdinalIgnoreCase));
                if (paramsKey != null && data[paramsKey] is JsonElement paramsElem && paramsElem.ValueKind == JsonValueKind.Object)
                {
                    var newParams = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
                    foreach (var prop in paramsElem.EnumerateObject())
                    {
                        newParams[prop.Name] = prop.Value.ValueKind == JsonValueKind.String ? prop.Value.GetString()! : prop.Value;

                        if (prop.Name.EndsWith("Id", StringComparison.OrdinalIgnoreCase) && prop.Value.ValueKind == JsonValueKind.String)
                        {
                            var id = prop.Value.GetString()!;
                            if (userNames.TryGetValue(id, out var user))
                            {
                                var displayName = (isCustomer && user.IsEmployee && supportConversationIds.Contains(msg.ConversationId)) ? null : user.Name;
                                
                                var nameKey = prop.Name.EndsWith("Id", StringComparison.Ordinal) 
                                    ? prop.Name.Substring(0, prop.Name.Length - 2) + "Name"
                                    : prop.Name.ToLower().EndsWith("id")
                                        ? prop.Name.Substring(0, prop.Name.Length - 2) + "Name"
                                        : prop.Name + "Name";
                                newParams[nameKey] = displayName;
                                
                                var translationsKey = nameKey + "Translations";
                                newParams[translationsKey] = (isCustomer && user.IsEmployee && supportConversationIds.Contains(msg.ConversationId)) ? null : user.Translations;
                            }
                        }
                    }

                    if (!string.IsNullOrEmpty(msg.SenderId) && userNames.TryGetValue(msg.SenderId, out var sUser))
                    {
                        var sDisplayName = (isCustomer && sUser.IsEmployee && supportConversationIds.Contains(msg.ConversationId)) ? null : sUser.Name;
                        var sTranslations = (isCustomer && sUser.IsEmployee && supportConversationIds.Contains(msg.ConversationId)) ? null : sUser.Translations;
                        
                        if (!newParams.ContainsKey("senderName")) newParams["senderName"] = sDisplayName;
                        if (!newParams.ContainsKey("senderNameTranslations")) newParams["senderNameTranslations"] = sTranslations;
                        
                        msg.SenderName = sDisplayName;
                        msg.SenderTranslations = sTranslations;
                    }

                    data[paramsKey] = newParams;
                    msg.Body = JsonSerializer.Serialize(data, serializeOptions);
                }
            }
            catch { }
        }
    }

    private Task HydrateSystemMessageAsync(ChatMessageResponse? message, string langCode, bool isCustomer, CancellationToken ct)
    {
        if (message == null || !message.IsSystemMessage) return Task.CompletedTask;
        return HydrateSystemMessagesAsync(new[] { message }, langCode, isCustomer, ct);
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
