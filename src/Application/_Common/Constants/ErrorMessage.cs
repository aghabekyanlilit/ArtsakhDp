namespace ArtsakhApp.Application._Common.Constants;

public class ErrorMessage
{
    public const string VerificationCodeExpired = "Կոդն այլևս վավեր չէ";
    public const string PasswordResetFailed = "Գաղտնաբառը չի հաջողվել փոխել";
    public const string MaxConfirmEmailAttemptCnt = "Դուք սպառել եք էլ․ հասցեն հաստատելու հնարավորությունների քանակը";
    public const string EmailAlreadyConfirmed = "Դուք արդեն հաստատել եք Ձեր էլեկտրոնային հասցեն";
    public const string EmailConfirmLinkExpired = "Էլ․ հասցեն հաստատելու ժամանակը սպառվել է";
    public const string EmailSendFailed = "Չի հաջողվել հաղորդագրություն ուղարկել";
    public const string InvalidEmailLink = "Հաստատման հղումն անվավեր է";
    public const string CodeCheckMaxCnt = "Դուք սպառել եք կոդը ստուգելու հնարավորությունների քանակը";
    public const string InvalidCode = "Մուտքագրված կոդն անվավեր է";
    public const string RegisterCodeLimit =
        "Դուք սպառել եք բոլոր հնարավորությունները ու չեք կարողանա գրանցվել համակարգում։ Խնդրում ենք դիմել բանկ";
    public const string CreateFailed = "Տվյալների մուտքագրումը ձախողվեց";
    public const string PasswordChangeFailed = "Գաղտնաբառի փոփոխությունը ձախողվեց";
    public const string RepeatablePassword = "Անվտանգության նկատառումներից ելնելով, Դուք չեք կարող նորից օգտագործել հին գաղտնաբառը";
    public const string ChangePasswordAccess = "Դուք հիմա չեք կարող փոխել գաղտնաբառը";
    public const string MustBeAdult = "Համակարգում կարող են գրանցվել միայն չափահաս անձինք";
    public const string DocumentsExpired = "Փաստաթղթերի ժամկետը լրացել է";
    public const string DeadPerson = "Մուտքագրված տվյալներին համապատասխան անձ չի գտնվել։ Խնդրում ենք մուտքագրել վավեր տվյալներ կամ դիմել բանկ։";
    public const string DataNotFound = "Մուտքագրված տվյալներին համապատասխան անձ չի գտնվել։";
    public const string DataNotMatch = "Տվյալների անհամապատասխանություն։ Խնդրում ենք մուտքագրել վավեր տվյալներ կամ դիմել բանկ։";

    public const string EkengMaxLimit =
        "Ձեր տվյալների հետ առաջացել են որոշ խնդիրներ։ Մանարամասն տեղեկությունների համար դիմել բանկ";

    public const string  DeletionNotAllowed = "Հնարավոր չէ ջնջել, քանի որ այն կապված է այլ էությունների հետ";
    public const string InvalidRecaptchaToken = "Գործողությունը չի հաջողվել կատարել։ Փորձեք մի փոքր ուշ։";
    public const string AdminBlockCustomerProfile = "Ձեր օգտահաշիվը արգելափակված է։ Մանրամասների համար դիմեք բանկ";
    public const string AdminBlockEmployeeProfile = "Ձեր օգտահաշիվը արգելափակված է։ Մանրամասների համար դիմեք ադմինիստրատորին";
    public const string ResendRateLimit = "Դուք կարող եք ստանալ նոր կոդ քիչ հետո";
    public const string ResendTimeLimit = "Դուք կարող եք ստանալ նոր կոդ քիչ հետո";
    public const string CannotSendCode = "Չի հաջողվել ուղարկել կոդը";
    public const string CannotSendSmsMessage = "Չի հաջողվել ուղարկել  հաղորդագրությունը";
    public const string EmployeeNotRelatedLoanType = "Ոչ մի աշխատակից կցված չէ այս վարկատեսակին";
    public const string EmployeeNotFound = "Աշխատակից չի գտնվել";
    public const string CustomerNotFound = "Հաճախորդը չի գտնվել";
    public const string EmailResendRateLimit = "Նոր հաղորդագրություն կարող եք ստանալ քիչ հետո";
    public const string SmsLockoutMessage = "Դուք կարող եք կրկին փորձել {0} րոպեից։";
    public const string PhoneNumberAlreadyConfirmed = "Հեռախոսահամարը արդեն հաստատված է";
    public const string PhoneNumberDoesntExist = "Հեռախոսահամարը համակարգում գոյություն չունի";
}
