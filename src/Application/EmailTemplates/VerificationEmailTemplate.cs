using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.EmailTemplates;
public static class VerificationEmailTemplate
{
    public static (string Subject, string PlainText, string HtmlText) Get(Language language, string code)
    {
        return language switch
        {
            Language.Hy => (
               "Ձեր հաստատման կոդը",
               $"Ձեր հաստատման կոդը՝ {code}",
               $"<p>Ձեր հաստատման կոդը՝ <strong>{code}</strong></p>"
           ),
            Language.Ru => (
                "Ваш код подтверждения",
                $"Ваш код подтверждения: {code}",
                $"<p>Ваш код подтверждения: <strong>{code}</strong></p>"
            ),
            Language.En or _ => (
                "Your verification code",
                $"Your verification code: {code}",
                $"<p>Your verification code: <strong>{code}</strong></p>"
            )
        };
    }
}

