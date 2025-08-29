using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application._Common.Helpers;
public static class VerificationStatusHelper
{
    public static void ValidateStatusTransition(
        VerificationStatus oldStatus,
        VerificationStatus newStatus,
        bool isAdminOrCoordinator)
    {
        if (oldStatus == newStatus)
            return;

        if (newStatus == VerificationStatus.Rejected)
        {
            if (oldStatus == VerificationStatus.Approved && !isAdminOrCoordinator)
                throw new InvalidOperationException("Only Admin or Coordinator can move from Approved to Rejected.");
            return;
        }

        int diff = (int)newStatus - (int)oldStatus;

        if (diff > 0)
        {
            if (diff > 1)
                throw new RestApiResponseException(
                    "Step-by-step movement is required when moving ahead. You can only move one step at a time.");
            return;
        }

        if (isAdminOrCoordinator)
            return;

        if (Math.Abs(diff) > 1)
            throw new RestApiResponseException(
                "Step-by-step movement is required when moving back. You can only move one step at a time.");

        if (oldStatus is VerificationStatus.Rejected or VerificationStatus.Approved)
            throw new RestApiResponseException(
                "You cannot move back from Rejected or Approved status.");
    }
}

