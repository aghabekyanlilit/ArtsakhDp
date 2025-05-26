namespace ArtsakhApp.Application._Common.Helpers;
public static class TranslationHelper
{
    public static string GetLocalizedValue(Dictionary<string, string>? values, string preferredLanguage)
    {
        if (values == null || values.Count == 0)
            return string.Empty;

        if (values.TryGetValue(preferredLanguage, out var exactMatch))
            return exactMatch;

        return values.Values.FirstOrDefault() ?? string.Empty;
    }
}
