using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Common.Helpers;
public static class LanguageHelper
{
    public static string ToCode(this Language lang)
    {
        return lang.ToString().ToLower();
    }
}
