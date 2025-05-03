namespace ArtsakhBankLoans.Application._Common.Constants;

public class ValidationMessage
{
    public const string Required = "Պարտադիր լրացման դաշտ";
    public const string EmailAlreadyExists = "Մուտքագրված էլ․ հասցեն արդեն օգտագործվում է";
    public const string EmailInvalidLength = "Էլ. հասցեի անվավեր երկարություն";
    public const string InvalidEmailFormat = "Էլ. հասցեի անվավեր ձևաչափ";
    public const string InvalidSmsCode = "Անվավեր SMS կոդ";
    public const string InvalidSocialCardFormat = "ՀԾՀ-ն պետք է պարունակի միայն 10 թվանշան";
    public const string InvalidSocialCardLength = "ՀԾՀ-ն պետք է պարունակի 10 նիշ";
    public const string PhoneAlreadyExists = "Մուտքագրված հեռախոսահամարն արդեն օգտագործվում է";
    public const string InvalidPhoneFormat = "Հեռախոսահամարը պետք է պարունակի միայն թվանշաններ";
    public const string SmsAttemptCount = "Փորձերի առավելագույն քանակը գերազանցվել է";
    public const string SocialCardAlreadyExists = "ՀԾՀ-ն արդեն օգտագործվում է";
    public const string InvalidPasswordFormat = "Գաղտնաբառի սխալ ձևաչափ";
    public const string PasswordInvalidLength = "Գաղտնաբառը պետք է պարունակի 8-40 նիշ";
    public const string InvalidPasswordConfirm = "Գաղտնաբառերը չեն համընկնում";
    public const string ArmLetters = "Թույլատրվում է մուտքագրել միայն հայերեն տառեր, գծիկ և բացատ";
    public const string RoleDoesNotExist = "Այդպիսի 'Դեր' գոյություն չունի";
    public const string UsernamePattern = "Օգտանունը պետք է սկսվի անգլերեն տառով, կարող է պարունակել անգլերեն տառեր, " +
                                          "թվեր և կազմված լինի 6-15 նիշից։";
    public const string InvalidCredentials = "Սխալ հեռախոսահամար և/կամ գաղտնաբառ";
    public const string ProductCategoryNameExists = "Այդ անվանումով կատեգորիա արդեն գոյություն ունի";
    public const string UniqueUsername = "Մուտքագրված օգտանունն արդեն օգտագործվում է";
    public const string AccountLockout = "account locked out";
}
