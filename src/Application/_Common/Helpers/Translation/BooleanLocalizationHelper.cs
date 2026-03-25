using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application._Common.Helpers.Translation;

public static class BooleanLocalizationHelper
{
    public static string ToLocalizedText(bool value, Language language)
    {
        return language switch
        {
            Language.Hy => value ? "Այո" : "Ոչ",
            Language.Ru => value ? "Да" : "Нет",
            Language.En => value ? "Yes" : "No",

            _ => value ? "Yes" : "No"
        };
    }

    public static string ToLocalizedText(bool? value, Language language)
    {
        return ToLocalizedText(value ?? false, language);
    }
}
