using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application._Common.Helpers;

public static class NotificationMessageHelper
{
    public static string Get(
        Dictionary<Language, string> map,
        Language lang)
    {
        return map.TryGetValue(lang, out var value)
            ? value
            : map[Language.Hy];
    }
}
