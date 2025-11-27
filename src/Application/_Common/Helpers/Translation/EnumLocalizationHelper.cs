using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application._Common.Helpers.Translation;
public static class EnumLocalizationHelper
{
    public static string ToLocalizedString(this VerificationStatus status, Language lang)
    {
        return status switch
        {
            VerificationStatus.None => lang switch
            {
                Language.Hy => "Անավարտ տվյալներ",
                Language.En => "Incomplete data",
                Language.Ru => "Неполные данные",
                _ => status.ToString()
            },
            VerificationStatus.Pending => lang switch
            {
                Language.Hy => "Նոր",
                Language.En => "New",
                Language.Ru => "Новые",
                _ => status.ToString()
            },
            VerificationStatus.InProgress => lang switch
            {
                Language.Hy => "Ընթացքի մեջ",
                Language.En => "In progress",
                Language.Ru => "В обработке",
                _ => status.ToString()
            },
            VerificationStatus.UnderReview => lang switch
            {
                Language.Hy => "Ստուգման փուլում",
                Language.En => "Under review",
                Language.Ru => "На проверке",
                _ => status.ToString()
            },
            VerificationStatus.Approved => lang switch
            {
                Language.Hy => "Հաստատված",
                Language.En => "Approved",
                Language.Ru => "Утверждено",
                _ => status.ToString()
            },
            VerificationStatus.Rejected => lang switch
            {
                Language.Hy => "Մերժված",
                Language.En => "Rejected",
                Language.Ru => "Отклонено",
                _ => status.ToString()
            },
           
            _ => status.ToString()
        };
    }
}
