using ArtsakhApp.Application._Common.Models;

namespace ArtsakhApp.Application._Common.Constants;
public static class AppErrors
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
}
