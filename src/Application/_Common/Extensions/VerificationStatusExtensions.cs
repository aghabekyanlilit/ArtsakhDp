using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application._Common.Extensions;
public static class VerificationStatusExtensions
{
    public static ActionType ToRequiredActionType(this VerificationStatus status)
    {
        return status switch
        {
            VerificationStatus.InProgress => ActionType.Process,
            VerificationStatus.UnderReview => ActionType.Review,
            VerificationStatus.Approved => ActionType.Review,
            VerificationStatus.Rejected => ActionType.Reject,
            _ => throw new RestApiResponseException("Invalid status change target.")
        };
    }

    public static ActionType GetRequiredActionType(this VerificationStatus oldStatus, VerificationStatus newStatus)
    {
        return newStatus == VerificationStatus.Rejected || oldStatus == VerificationStatus.Pending
           ? newStatus.ToRequiredActionType()
           : oldStatus.ToRequiredActionType();
    }

    public static HistoryEventType ToHistoryEventType(this VerificationStatus status)
    {
        return status switch
        {
            VerificationStatus.Pending => HistoryEventType.Submitted,
            VerificationStatus.InProgress => HistoryEventType.Process,
            VerificationStatus.UnderReview => HistoryEventType.Review,
            VerificationStatus.Approved => HistoryEventType.Approve,
            VerificationStatus.Rejected => HistoryEventType.Reject,
            _ => HistoryEventType.Update
        };
    }
}
