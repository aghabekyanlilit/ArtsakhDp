namespace ArtsakhApp.Domain.Entities.Chatting;

public class UserNotification : BaseEntity
{
    public string UserId { set; get; }
    public string? UserEmail { get; set; }
    public string? UserPhoneNumber { get; set; }
    public User User { set; get; }

    public SendingState EmailState { get; set; } = SendingState.Pending;
    public SendingState SmsState { get; set; } = SendingState.Pending;
    public SendingState InAppState { get; set; } = SendingState.Pending;

    public bool IsRead { get; set; }
    public DateTimeOffset? ReadAt { get; set; }

    public Notification Notification { get; set; }
    public Guid NotificationId { get; set; }

    public UserNotification(string userId, string? userEmail, string? userPhoneNumber, Guid notificationId)
    {
        UserId = userId;
        NotificationId = notificationId;
        UserPhoneNumber = userPhoneNumber;
        UserEmail = userEmail;
    }
}
