using ArtsakhApp.Domain.Enums;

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

    public static (Language? lang, string? value) GetFirstValueWithLanguageEnum(Dictionary<string, string>? localizedField)
    {
        if (localizedField == null || localizedField.Count == 0)
            return (null, null);

        var first = localizedField.First();

        if (Enum.TryParse<Language>(first.Key, ignoreCase: true, out var langEnum))
        {
            return (langEnum, first.Value);
        }

        return (null, first.Value);
    }
}
