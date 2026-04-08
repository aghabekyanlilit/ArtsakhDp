namespace ArtsakhApp.Domain.Enums;

public enum HistoryEventType
{
    None,

    Created,
    Attached,
    Updated,
    Deleted,

    PhoneChanged,
    EmailChanged,
    PasswordChanged,
    PasswordForgotReset,
    PasswordAdminReset,

    RevertedToNew,
    MoveToInProgress,     
    MoveToUnderReview,
    Approved,
    Rejected,

    Deactivated,
    Reactivated,
    Published,
    Confirmed,
    Blocked,
    Unblocked
}
