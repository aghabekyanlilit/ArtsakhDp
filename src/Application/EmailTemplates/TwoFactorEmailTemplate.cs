using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.EmailTemplates;
public static class TwoFactorEmailTemplate
{
    public static (string Subject, string PlainText, string HtmlText) Get(Language language, string code)
    {
        return language switch
        {
            Language.Hy => (
                "Երկքայլ նույնականացման կոդ",
                $"Ձեր մուտքի կոդը՝ {code}",
                $"<p>Ձեր մուտքի կոդը՝ <strong>{code}</strong></p>"
            ),
            Language.Ru => (
                "Код двухфакторной аутентификации",
                $"Ваш код для входа: {code}",
                $"<p>Ваш код для входа: <strong>{code}</strong></p>"
            ),
            Language.En or _ => (
                "Two-factor authentication code",
                $"Your sign-in code: {code}",
                $"<p>Your sign-in code: <strong>{code}</strong></p>"
            )
        };
    }
}

