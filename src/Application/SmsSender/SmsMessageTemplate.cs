using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.SmsSender;

public static class SmsMessageTemplate
{
    public static string Get(Language language, string code)
    {
        return language switch
        {
            Language.Hy => $"Ձեր հաստատման կոդը՝ {code}",
            Language.Ru => $"Ваш код подтверждения: {code}",
            Language.En or _ => $"Your verification code: {code}"
        };
    }
}
