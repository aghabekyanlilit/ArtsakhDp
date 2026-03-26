using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application._Common.Constants;

public static class NotificationMessage
{
    public static readonly Dictionary<Language, string> VerificationApprovedTitle = new()
    {
        [Language.Hy] = "Նույնականացումը հաստատվել է",
        [Language.Ru] = "Верификация подтверждена",
        [Language.En] = "Verification Approved"
    };

    public static readonly Dictionary<Language, string> VerificationApprovedBody = new()
    {
        [Language.Hy] = "Ձեր նույնականացումը հաջողությամբ հաստատվել է:",
        [Language.Ru] = "Ваша верификация успешно завершена.",
        [Language.En] = "Your verification has been successfully approved."
    };

    public static readonly Dictionary<Language, string> VerificationRejectedTitle = new()
    {
        [Language.Hy] = "Նույնականացումը մերժվել է",
        [Language.Ru] = "Верификация отклонена",
        [Language.En] = "Verification Rejected"
    };

    public static readonly Dictionary<Language, string> VerificationRejectedBody = new()
    {
        [Language.Hy] = "Ձեր նույնականացումը մերժվել է: Պատճառ՝ {0}",
        [Language.Ru] = "Ваша верификация отклонена. Причина: {0}",
        [Language.En] = "Your verification has been rejected. Reason: {0}"
    };

    public static readonly Dictionary<Language, string> FamilyApprovedTitle = new()
    {
        [Language.Hy] = "Ընտանիքի անդամի նույնականացումը հաստատվել է",
        [Language.Ru] = "Верификация члена семьи подтверждена",
        [Language.En] = "Family Member Verification Approved"
    };

    public static readonly Dictionary<Language, string> FamilyApprovedBody = new()
    {
        [Language.Hy] = "{0}-ի նույնականացումը հաջողությամբ հաստատվել է:",
        [Language.Ru] = "Верификация для {0} успешно завершена.",
        [Language.En] = "Verification for {0} has been successfully approved."
    };

    public static readonly Dictionary<Language, string> FamilyRejectedTitle = new()
    {
        [Language.Hy] = "Ընտանիքի անդամի նույնականացումը մերժվել է",
        [Language.Ru] = "Верификация члена семьи отклонена",
        [Language.En] = "Family Member Verification Rejected"
    };

    public static readonly Dictionary<Language, string> FamilyRejectedBody = new()
    {
        [Language.Hy] = "{0}-ի նույնականացումը մերժվել է: Պատճառ՝ {1}",
        [Language.Ru] = "Верификация для {0} отклонена. Причина: {1}",
        [Language.En] = "Verification for {0} has been rejected. Reason: {1}"
    };
}
