using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application._Common.Helpers;
public static class TranslationHelper
{
    public static string GetLocalizedValue(IEnumerable<PersonTranslation>? translations, string preferredLanguage, Func<PersonTranslation, string?> selector)
    {
        if (translations == null || !translations.Any())
            return string.Empty;

        var exactMatch = translations.FirstOrDefault(t => string.Equals(t.Language, preferredLanguage, StringComparison.OrdinalIgnoreCase));
        if (exactMatch != null)
            return selector(exactMatch) ?? string.Empty;

        return selector(translations.OrderBy(t => t.Created).First()) ?? string.Empty;
    }

    public static (Language? Language, string Value) GetTranslationWithLanguage(
        IEnumerable<PersonTranslation>? translations,
        Func<PersonTranslation, string?> selector,
        bool getLast = false)
    {
        if (translations == null || !translations.Any())
            return (null, string.Empty);

        var ordered = getLast
            ? translations.OrderByDescending(t => t.LastModified)
            : translations.OrderBy(t => t.Created);

        var translation = ordered.First();
        var value = selector(translation) ?? string.Empty;

        if (Enum.TryParse<Language>(translation.Language, true, out var langEnum))
        {
            return (langEnum, value);
        }

        return (null, value);
    }
}
