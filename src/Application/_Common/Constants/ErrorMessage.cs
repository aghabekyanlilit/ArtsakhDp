namespace ArtsakhApp.Application._Common.Constants;

public class ErrorMessage
{
    public const string VerificationCodeExpired = "VerificationCodeExpired";
    public const string PasswordResetFailed = "Failed to reset the password";
    public const string MaxConfirmEmailAttemptCnt = "You have reached the maximum number of attempts to confirm your email address";
    public const string EmailAlreadyConfirmed = "EmailAlreadyConfirmed";
    public const string EmailConfirmLinkExpired = "The email confirmation link has expired";
    public const string EmailSendFailed = "Failed to send the message";
    public const string InvalidEmailLink = "The confirmation link is invalid";
    public const string CodeCheckMaxCnt = "CodeCheckMaxCnt";
    public const string InvalidCode = "InvalidCode";
    public const string RegisterCodeLimit = "You have exhausted all available attempts and cannot register in the system. Please contact the bank";
    public const string CreateFailed = "CreateFailed";
    public const string PasswordChangeFailed = "PasswordChangeFailed";
    public const string RepeatablePassword = "For security reasons, you cannot reuse your old password";
    public const string ChangePasswordAccess = "You are not allowed to change the password at this time";
    public const string MustBeAdult = "Only adults are allowed to register in the system";
    public const string DocumentsExpired = "Your documents have expired";
    public const string DeadPerson = "No person was found matching the entered data. Please enter valid data or contact the bank";
    public const string DataNotFound = "No data was found matching the entered information";
    public const string DataNotMatch = "Data inconsistency. Please enter valid data or contact the bank";
    public const string EkengMaxLimit = "There were some issues with your data. For more information, please contact the bank";
    public const string DeletionNotAllowed = "Cannot delete because it is linked to other entities";
    public const string InvalidRecaptchaToken = "The operation could not be completed. Please try again later";
    public const string AdminBlockCustomerProfile = "Your account has been blocked. For details, please contact the bank";
    public const string AdminBlockEmployeeProfile = "Your account has been blocked. For details, please contact the administrator";
    public const string ResendRateLimit = "ResendRateLimit";
    public const string ResendTimeLimit = "ResendTimeLimit";
    public const string CannotSendCode = "CannotSendCode";
    public const string CannotSendSmsMessage = "Failed to send the message";
    public const string EmployeeNotRelatedLoanType = "No employee is assigned to this loan type";
    public const string EmployeeNotFound = "Employee not found";
    public const string CustomerNotFound = "Customer not found";
    public const string EmailResendRateLimit = "You can request a new email shortly";
    public const string SmsLockoutMessageMin = "SmsLockoutMessageMin";
    public const string SmsLockoutMessageSec = "SmsLockoutMessageSec";
    public const string PhoneNumberAlreadyConfirmed = "PhoneNumberAlreadyConfirmed";
    public const string PhoneNumberDoesntExist = "PhoneNumberDoesntExist";
    public const string PhoneNumberRequired = "PhoneNumberRequired";
    public const string EmailRequired = "EmailRequired";
    public const string InvalidContactType = "InvalidContactType";
    public const string ExceededMessageAttempts = "ExceededMessageAttempts";
    public const string ExceededDailyPhoneChanges = "ExceededDailyPhoneChanges";
    public const string ExceededDailyEmailChanges = "ExceededDailyEmailChanges";
    public const string DeactivatedEmployeePasswordReset = "DeactivatedEmployeePasswordReset";
    public const string InvalidPasswordConfirm = "InvalidPasswordConfirm";
}
