using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Notifications.Services;

public static class NotificationTemplates
{
    public static string GetReasonPrefix(Language lang) => lang switch
    {
        Language.Hy => "Պատճառ՝",
        Language.Ru => "Причина:",
        Language.En or _ => "Reason:"
    };

    public static string FormatReason(Language lang, string? comment)
    {
        if (string.IsNullOrWhiteSpace(comment)) return string.Empty;
        return $" {GetReasonPrefix(lang)} {comment.Trim()}";
    }

    public static string? Get(Language lang, string key, Dictionary<string, object>? parameters)
    {
        var name = parameters?.TryGetValue("name", out var n) == true ? n?.ToString() : 
                   parameters?.TryGetValue("sendNotification", out var sn) == true ? sn?.ToString() : null;
        
        var rawReason = parameters?.TryGetValue("reason", out var r) == true ? r?.ToString() : null;
        var reason = FormatReason(lang, rawReason);

        return key switch
        {
            // --- Verification ---
            "nots.verificationApprovedTitle" => lang switch
            {
                Language.Hy => "Հաստատումը կատարված է",
                Language.Ru => "Верификация одобрена",
                _ => "Verification Approved"
            },
            "nots.verificationRejectedTitle" => lang switch
            {
                Language.Hy => "Հաստատումը մերժված է",
                Language.Ru => "Верификация отклонена",
                _ => "Verification Rejected"
            },
            "nots.verificationApprovedBody" => lang switch
            {
                Language.Hy => "Ձեր հաստատումը հաջողությամբ կատարվել է:",
                Language.Ru => "Ваша верификация успешно одобрена.",
                _ => "Your verification has been successfully approved."
            },
            "nots.verificationRejectedBody" => lang switch
            {
                Language.Hy => $"Ձեր հաստատումը մերժվել է:{reason}",
                Language.Ru => $"Ваша верификация отклонена.{reason}",
                _ => $"Your verification has been rejected.{reason}"
            },

            // --- Family Member Verification ---
            "nots.familyApprovedTitle" => lang switch
            {
                Language.Hy => "Ընտանիքի անդամի հաստատումը կատարված է",
                Language.Ru => "Верификация члена семьи одобрена",
                _ => "Family Member Verification Approved"
            },
            "nots.familyRejectedTitle" => lang switch
            {
                Language.Hy => "Ընտանիքի անդամի հաստատումը մերժված է",
                Language.Ru => "Верификация члена семьи отклонена",
                _ => "Family Member Verification Rejected"
            },
            "nots.familyApprovedBody" => lang switch
            {
                Language.Hy => $"{name}-ի հաստատումը հաջողությամբ կատարվել է:",
                Language.Ru => $"Верификация {name} успешно одобрена.",
                _ => $"Verification for {name} has been successfully approved."
            },
            "nots.familyRejectedBody" => lang switch
            {
                Language.Hy => $"{name}-ի հաստատումը մերժվել է:{reason}",
                Language.Ru => $"Верификация {name} отклонена.{reason}",
                _ => $"Verification for {name} has been rejected.{reason}"
            },

            // --- Common / Technical ---
            "nots.techMaintenance" => lang switch
            {
                Language.Hy => "Տեխնիկական ծանուցումներ",
                Language.Ru => "Технические уведомления",
                _ => "Technical Notifications"
            },
            "nots.sendNotificationParam" => lang switch
            {
                Language.Hy => $"Ուղարկել ծանուցում {name} օգտատիրոջը",
                Language.Ru => $"Отправить уведомление пользователю {name}",
                _ => $"Send notification to {name}"
            },
            "nots.sendNotification" => lang switch
            {
                Language.Hy => "Ուղարկել ծանուցում",
                Language.Ru => "Отправить уведомление",
                _ => "Send notification"
            },
            "nots.body" => lang switch
            {
                Language.Hy => "Նկարագրություն",
                Language.Ru => "Текст",
                _ => "Body"
            },
            "nots.title" => lang switch
            {
                Language.Hy => "Ծանուցումներ",
                Language.Ru => "Уведомления",
                _ => "Notifications"
            },
            
            _ => null
        };
    }
}
