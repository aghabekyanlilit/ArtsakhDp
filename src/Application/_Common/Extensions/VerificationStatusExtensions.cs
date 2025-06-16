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
            VerificationStatus.Approved => ActionType.Approve,
            VerificationStatus.Rejected => ActionType.Reject,
            _ => throw new RestApiResponseException("Invalid status change target.")
        };
    }
}
