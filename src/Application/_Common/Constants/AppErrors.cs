using ArtsakhApp.Application._Common.Models;

namespace ArtsakhApp.Application._Common.Constants;
public static class AppErrors
{
    public static class UserErrors
    {
        public static readonly ResultError UserNotFound = new
        (
            "UserNotFound",
            "User Not Found"
        );

        public static readonly ResultError UserIdRequired = new(
            "UserIdRequired",
            "User ID is required."
        );

        public static readonly ResultError TemporarilyBlocked = new(
            "USER_TEMPORARILY_BLOCKED",
            "Your account is temporarily blocked due to multiple failed attempts."
        );

        public static ResultError CreateTemporarilyBlockedError(TimeSpan remaining)
        {
            var minutes = remaining.Minutes;
            var seconds = remaining.Seconds;

            var message = minutes > 0
                ? $"Your account is locked for {minutes} minute(s)."
                : $"Your account is locked for {seconds} second(s).";

            return new ResultError(
                TemporarilyBlocked.Code,
                message,
                new Dictionary<string, object>
                {
                    ["blockedUntilMinutes"] = minutes,
                    ["blockedUntilSeconds"] = seconds,
                    ["blockedUntilUtc"] = DateTime.UtcNow.Add(remaining)
                }
            );
        }
    }

    public static class PersonErrors
    {
        public static readonly ResultError NotFound = new(
            "NOT_FOUND",
            "Person with the specified SocialCard was not found."
        );

        public static readonly ResultError DataMismatch = new(
            "DATA_MISMATCH",
            "Entered data are incorrect."
        );

        public static readonly ResultError InvalidSSN = new(
            "INVALID_SSN",
            "Entered SSN is not correct."
        );
    }

    public static class VerificationErrors
    {
        public static readonly ResultError VerificationResendLimit = new(
            "VerificationResendLimit",
            "You have reached the resend limit. Please try again later."
        );

        public static readonly ResultError VerificationUserLocked = new(
            "VerificationUserLocked",
            "Your account is temporarily locked due to multiple failed attempts."
        );

        public static readonly ResultError CannotSendCode = new(
            "CannotSendCode",
            "Failed to send the verification code."
        );

        public static readonly ResultError InvalidCode = new(
            "InvalidCode",
            "The verification code you entered is invalid."
        );

        public static readonly ResultError VerificationCodeExpired = new(
            "VerificationCodeExpired",
            "The verification code has expired."
        );

        public static readonly ResultError CodeCheckMaxCountExceeded = new(
            "CodeCheckMaxCountExceeded",
            "You have exceeded the maximum number of verification attempts."
        );

        public static ResultError CreateUserLockedError(TimeSpan remaining)
        {
            var minutes = remaining.Minutes;
            var seconds = remaining.Seconds;

            var message = minutes > 0
                ? $"You are locked out for {minutes} minute(s)."
                : $"You are locked out for {seconds} second(s).";

            return new ResultError(
                VerificationUserLocked.Code,
                message,
                new Dictionary<string, object>
                {
                    ["LockoutMinutes"] = minutes,
                    ["LockoutSeconds"] = seconds
                }
            );
        }
    }

    public static class ContactChangeErrors
    {
        public static readonly ResultError PhoneAlreadyCurrent = new(
            "PHONE_ALREADY_CURRENT",
            "The phone number is already your current number."
        );

        public static readonly ResultError PhoneAlreadyInUse = new(
            "PHONE_ALREADY_IN_USE",
            "The requested phone number is already in use."
        );

        public static readonly ResultError EmailAlreadyCurrent = new(
            "EMAIL_ALREADY_CURRENT",
            "The email address is already your current email."
        );

        public static readonly ResultError EmailAlreadyInUse = new(
            "EMAIL_ALREADY_IN_USE",
            "The requested email address is already in use."
        );

        public static readonly ResultError DailyPhoneChangeLimitExceeded = new(
            "DAILY_PHONE_CHANGE_LIMIT_EXCEEDED",
            "You have reached the daily limit for phone number changes."
        );

        public static readonly ResultError DailyEmailChangeLimitExceeded = new(
            "DAILY_EMAIL_CHANGE_LIMIT_EXCEEDED",
            "You have reached the daily limit for email address changes."
        );
    }

    public static class PersonRelationshipErrors
    {
        public static readonly ResultError AlreadyAttached = new(
            "PERSON_ALREADY_ATTACHED",
            "This person is already attached as a family member."
        );

        public static readonly ResultError MaxFamilyMembersReached = new(
           "MAX_FAMILY_MEMBERS_REACHED",
           "You have reached the maximum allowed number of family members."
        );
    }

    public static class ChatErrors
    {
        public static readonly ResultError RecipientBlockedSender = new(
            "RECIPIENT_BLOCKED_SENDER",
            "Your message could not be delivered."
        );

        public static readonly ResultError MergedUserCannotBeAdded = new(
            "MERGED_USER_CANNOT_BE_ADDED",
            "Merged user cannot be added to a group chat."
        );

        public static readonly ResultError DisabledUserCannotBeAdded = new(
            "DISABLED_USER_CANNOT_BE_ADDED",
            "Disabled user cannot be added to a group chat."
        );

        public static readonly ResultError DirectChatWithEmployeeNotAllowed = new(
            "DIRECT_CHAT_WITH_EMPLOYEE_NOT_ALLOWED",
            "Direct chat with employees is not allowed."
        );
        
        public static readonly ResultError EmployeeCannotBeAddedToGroup = new(
            "EMPLOYEE_CANNOT_BE_ADDED_TO_GROUP",
            "Employees cannot be added to group chats."
        );

        public static readonly ResultError ConversationIdOrRecipientIdRequired = new(
            "ConversationIdOrRecipientIdRequired",
            "Either ConversationId or RecipientId must be provided."
        );

        public static readonly ResultError SupportChatAlreadyExists = new(
            "SUPPORT_CHAT_ALREADY_EXISTS",
            "Support chat already exists for this customer."
        );

        //public static readonly ResultError RecipientIsDisabledOrMerged = new(
        //    "RECIPIENT_DISABLED_OR_MERGED",
        //    "Your message could not be delivered to this recipient."
        //);
    }

    public static class AssetErrors
    {
        public static readonly ResultError OwnerCannotBeCoOwner = new(
           "OWNER_CANNOT_BE_COOWNER",
           "The property owner cannot be added as a co-owner."
       );
    }
}
