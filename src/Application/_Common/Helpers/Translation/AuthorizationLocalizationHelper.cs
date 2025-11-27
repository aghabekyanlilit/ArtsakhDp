using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application._Common.Helpers.Translation;

public static class AuthorizationLocalizationHelper
{
    public static string ToLocalizedText(bool isUser, Language language)
    {
        return language switch
        {
            Language.Hy => isUser ? "Գրանցված" : "Ոչ գրանցված",
            Language.Ru => isUser ? "Авторизован" : "Неавторизован",
            Language.En => isUser ? "Authorized" : "Unauthorized",

            _ => isUser ? "Authorized" : "Unauthorized"
        };
    }
}

