using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application._Common.Constants;
public static class UserProgressStatusMapper
{
    public static readonly Dictionary<UserProgressStatus, RegistrationStatus?> RegistrationMap =
        new()
        {
            { UserProgressStatus.InitialProfileCompleted, RegistrationStatus.InitialProfileCompleted },
        };

    public static readonly Dictionary<UserProgressStatus, VerificationStatus?> VerificationMap =
        new()
        {
            { UserProgressStatus.Completed, VerificationStatus.Pending },
            { UserProgressStatus.InProgress, VerificationStatus.InProgress },
            { UserProgressStatus.UnderReview, VerificationStatus.UnderReview },
            { UserProgressStatus.Approved, VerificationStatus.Approved },
            { UserProgressStatus.Rejected, VerificationStatus.Rejected },
        };
}
