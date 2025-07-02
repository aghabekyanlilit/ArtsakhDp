using ArtsakhApp.Application._Common.Models;

namespace ArtsakhApp.Application._Common.Constants;
public static class AppErrors
{
    public static class UserErrors
    {
        public static readonly ResultError UserNotFound = new
        (
            "USER_NOT_FOUND",
            "User Not Found"
        );

        public static readonly ResultError UserIdRequired = new(
            "USER_ID_REQUIRED",
            "User ID is required."
        );
    }

    public static class VerificationErrors
    {
        public static readonly ResultError VerificationResendLimit = new(
            "VERIFICATION_RESEND_LIMIT",
            "You have reached the resend limit. Please try again later."
        );

        public static readonly ResultError VerificationUserLocked = new(
            "VERIFICATION_USER_LOCKED",
            "Your account is temporarily locked due to multiple failed attempts."
        );

        public static readonly ResultError CannotSendCode = new(
            "CANNOT_SEND_CODE",
            "Failed to send the verification code."
        );

        public static readonly ResultError InvalidCode = new(
            "INVALID_CODE",
            "The verification code you entered is invalid."
        );

        public static readonly ResultError VerificationCodeExpired = new(
            "VERIFICATION_CODE_EXPIRED",
            "The verification code has expired."
        );

        public static readonly ResultError CodeCheckMaxCountExceeded = new(
            "CODE_CHECK_MAX_COUNT_EXCEEDED",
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
}
