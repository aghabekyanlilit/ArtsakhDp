using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application._Common.Helpers;
public static class LanguageHelper
{
    public static string ToCode(this Language lang)
    {
        return lang.ToString().ToLower();
    }

    public static Language FromCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Language code cannot be null or empty.", nameof(code));

        if (Enum.TryParse<Language>(code, true, out var result))
            return result;

        throw new ArgumentException($"Invalid language code '{code}'.", nameof(code));
    }
}
