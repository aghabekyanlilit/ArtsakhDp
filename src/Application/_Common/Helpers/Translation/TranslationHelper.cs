using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application._Common.Helpers.Translation;
public static class TranslationHelper
{
    public static PersonTranslation? GetLocalizedTranslation(
        IEnumerable<PersonTranslation>? translations,
        string preferredLanguage)
    {
        if (translations == null || !translations.Any())
            return null;

        var match = translations.FirstOrDefault(
            t => string.Equals(t.Language, preferredLanguage, StringComparison.OrdinalIgnoreCase));

        return match ?? translations.MinBy(t => t.Created);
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

    public static string GetFullName(IEnumerable<PersonTranslation>? translations, string preferredLanguage, bool includeMiddleName = false)
    {
        var t = GetLocalizedTranslation(translations, preferredLanguage);
        if (t == null) return string.Empty;

        return includeMiddleName
            ? $"{t.LastName} {t.FirstName} {t.MiddleName}".Trim()
            : $"{t.FirstName} {t.LastName}".Trim();
    }
}
