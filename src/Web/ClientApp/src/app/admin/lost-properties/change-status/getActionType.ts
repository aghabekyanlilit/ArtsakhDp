import {ActionType, VerificationStatus} from "../../../web-api-client";

export function getActionType(verificationStatus: VerificationStatus): ActionType {
  switch (verificationStatus) {
    case VerificationStatus.Pending:
      return ActionType.Process;
    case VerificationStatus.InProgress:
      return ActionType.Process;
    case VerificationStatus.UnderReview:
      return ActionType.Review;
    case VerificationStatus.Rejected:
      return ActionType.Reject;
    default:
      return ActionType.None;
  }
}
