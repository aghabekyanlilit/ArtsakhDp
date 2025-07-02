namespace ArtsakhApp.Application._Common.Constants;

public class ErrorMessage
{
    public const string VerificationCodeExpired = "VerificationCodeExpired";
    public const string PasswordResetFailed = "Գաղտնաբառը չի հաջողվել փոխել";
    public const string MaxConfirmEmailAttemptCnt = "Դուք սպառել եք էլ․ հասցեն հաստատելու հնարավորությունների քանակը";
    public const string EmailAlreadyConfirmed = "EmailAlreadyConfirmed";
    public const string EmailConfirmLinkExpired = "Էլ․ հասցեն հաստատելու ժամանակը սպառվել է";
    public const string EmailSendFailed = "Չի հաջողվել հաղորդագրություն ուղարկել";
    public const string InvalidEmailLink = "Հաստատման հղումն անվավեր է";
    public const string CodeCheckMaxCnt = "CodeCheckMaxCnt";
    public const string InvalidCode = "InvalidCode";
    public const string RegisterCodeLimit =
        "Դուք սպառել եք բոլոր հնարավորությունները ու չեք կարողանա գրանցվել համակարգում։ Խնդրում ենք դիմել բանկ";
    public const string CreateFailed = "CreateFailed";
    public const string PasswordChangeFailed = "PasswordChangeFailed";
    public const string RepeatablePassword = "Անվտանգության նկատառումներից ելնելով, Դուք չեք կարող նորից օգտագործել հին գաղտնաբառը";
    public const string ChangePasswordAccess = "Դուք հիմա չեք կարող փոխել գաղտնաբառը";
    public const string MustBeAdult = "Համակարգում կարող են գրանցվել միայն չափահաս անձինք";
    public const string DocumentsExpired = "Փաստաթղթերի ժամկետը լրացել է";
    public const string DeadPerson = "Մուտքագրված տվյալներին համապատասխան անձ չի գտնվել։ Խնդրում ենք մուտքագրել վավեր տվյալներ կամ դիմել բանկ։";
    public const string DataNotFound = "Մուտքագրված տվյալներին համապատասխան անձ չի գտնվել։";
    public const string DataNotMatch = "Տվյալների անհամապատասխանություն։ Խնդրում ենք մուտքագրել վավեր տվյալներ կամ դիմել բանկ։";
    public const string DeletionNotAllowed = "Հնարավոր չէ ջնջել, քանի որ այն կապված է այլ էությունների հետ";
    public const string InvalidRecaptchaToken = "Գործողությունը չի հաջողվել կատարել։ Փորձեք մի փոքր ուշ։";
    public const string AdminBlockCustomerProfile = "Ձեր օգտահաշիվը արգելափակված է։ Մանրամասների համար դիմեք բանկ";
    public const string AdminBlockEmployeeProfile = "Ձեր օգտահաշիվը արգելափակված է։ Մանրամասների համար դիմեք ադմինիստրատորին";
    public const string ResendRateLimit = "ResendRateLimit";
    public const string ResendTimeLimit = "ResendTimeLimit";
    public const string CannotSendCode = "CannotSendCode";
    public const string CannotSendSmsMessage = "Չի հաջողվել ուղարկել  հաղորդագրությունը";
    public const string EmployeeNotRelatedLoanType = "Ոչ մի աշխատակից կցված չէ այս վարկատեսակին";
    public const string EmployeeNotFound = "Աշխատակից չի գտնվել";
    public const string CustomerNotFound = "Հաճախորդը չի գտնվել";
    public const string EmailResendRateLimit = "Նոր հաղորդագրություն կարող եք ստանալ քիչ հետո";
    public const string SmsLockoutMessage = "SmsLockoutMessageMin";
    public const string SmsLockoutMessageMin = "SmsLockoutMessageMin";
    public const string SmsLockoutMessageSec = "SmsLockoutMessageSec";
    public const string PhoneNumberAlreadyConfirmed = "PhoneNumberAlreadyConfirmed";
    public const string PhoneNumberDoesntExist = "PhoneNumberDoesntExist";
}
