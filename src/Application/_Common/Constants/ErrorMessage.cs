namespace ArtsakhApp.Application._Common.Constants;

public class ErrorMessage
{
    public const string VerificationCodeExpired = "The code is no longer valid";
    public const string PasswordResetFailed = "Failed to reset the password";
    public const string MaxConfirmEmailAttemptCnt = "You have reached the maximum number of attempts to confirm your email address";
    public const string EmailAlreadyConfirmed = "You have already confirmed your email address";
    public const string EmailConfirmLinkExpired = "The email confirmation link has expired";
    public const string EmailSendFailed = "Failed to send the message";
    public const string InvalidEmailLink = "The confirmation link is invalid";
    public const string CodeCheckMaxCnt = "You have reached the maximum number of attempts to check the code";
    public const string InvalidCode = "The entered code is invalid";
    public const string RegisterCodeLimit = "You have exhausted all available attempts and cannot register in the system. Please contact the bank";
    public const string CreateFailed = "Failed to save the data";
    public const string PasswordChangeFailed = "Failed to change the password";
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
    public const string ResendRateLimit = "You can request a new code shortly";
    public const string ResendTimeLimit = "You can request a new code shortly";
    public const string CannotSendCode = "Failed to send the code";
    public const string CannotSendSmsMessage = "Failed to send the message";
    public const string EmployeeNotRelatedLoanType = "No employee is assigned to this loan type";
    public const string EmployeeNotFound = "Employee not found";
    public const string CustomerNotFound = "Customer not found";
    public const string EmailResendRateLimit = "You can request a new email shortly";
    public const string SmsLockoutMessage = "You can try again";
    public const string PhoneNumberAlreadyConfirmed = "The phone number is already confirmed";
    public const string PhoneNumberDoesntExist = "The phone number does not exist in the system";
}
