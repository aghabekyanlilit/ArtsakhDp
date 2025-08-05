using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application._Common.Extensions;

public static class NotificationSendingTypeExtensions
{
    public static IEnumerable<NotificationSendingType> ToNotificationSendingTypeEnum(
        this ICollection<string> sendingTypes)
    {
        return sendingTypes.Select(s => Enum.Parse<NotificationSendingType>(s, ignoreCase: true));
    }
}
