namespace ArtsakhApp.Domain.Enums;
public enum RegistrationStatus
{
    None,
    InitialProfileCompleted,
    Completed,
    InProgress,     // В обработке
    UnderReview,    // Проверка
    Approved,
    Rejected
}
