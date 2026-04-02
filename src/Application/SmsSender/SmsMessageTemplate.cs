using System.Text.RegularExpressions;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.SmsSender;

public static class SmsMessageTemplate
{
    private static readonly Regex HtmlRegex = new Regex("<[^>]*>", RegexOptions.Compiled);

    public static string Get(Language language, string code)
    {
        return language switch
        {
            Language.Hy => $"Ձեր հաստատման կոդը՝ {code}",
            Language.Ru => $"Ваш код подтверждения: {code}",
            Language.En or _ => $"Your verification code: {code}"
        };
    }

    public static string GetNotificationMessage(string title, string? body)
    {
        var plainTitle = StripHtml(title);
        var plainBody = StripHtml(body);

        if (string.IsNullOrWhiteSpace(plainBody))
            return plainTitle;

        return $"{plainTitle}: {plainBody}";
    }

    private static string StripHtml(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return string.Empty;

        // Replace <br> and <p> tags with a space or newline if needed, but for SMS we'll just remove tags
        var stripped = HtmlRegex.Replace(input, string.Empty);
        
        // Handle common HTML entities
        stripped = stripped.Replace("&nbsp;", " ").Replace("&amp;", "&").Replace("&quot;", "\"").Replace("&lt;", "<").Replace("&gt;", ">");

        return stripped.Trim();
    }
}
