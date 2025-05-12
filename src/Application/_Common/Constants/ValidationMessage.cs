namespace ArtsakhBankLoans.Application._Common.Constants;

public class ValidationMessage
{
    public const string Required = "Обязательное поле";
    public const string EmailAlreadyExists = "Введённый адрес эл. почты уже используется";
    public const string EmailInvalidLength = "Недопустимая длина адреса эл. почты";
    public const string InvalidEmailFormat = "Неверный формат адреса эл. почты";
    public const string InvalidSmsCode = "Недопустимый SMS-код";
    public const string InvalidSocialCardFormat = "Социальная карта должна содержать только 10 цифр";
    public const string InvalidSocialCardLength = "Социальная карта должна содержать 10 символов";
    public const string PhoneAlreadyExists = "Введённый номер телефона уже используется";
    public const string InvalidPhoneFormat = "Номер телефона должен содержать только цифры";
    public const string SmsAttemptCount = "Превышено максимальное количество попыток";
    public const string SocialCardAlreadyExists = "Социальная карта уже используется";
    public const string InvalidPasswordFormat = "Неверный формат пароля";
    public const string PasswordInvalidLength = "Пароль должен содержать от 8 до 40 символов";
    public const string InvalidPasswordConfirm = "Пароли не совпадают";
    public const string ArmLetters = "Разрешён ввод только армянских букв, дефиса и пробела";
    public const string RoleDoesNotExist = "Такая роль не существует";
    public const string UsernamePattern = "Имя пользователя должно начинаться с английской буквы, может содержать английские буквы, цифры и состоять из 6–15 символов.";
    public const string InvalidCredentials = "Неверный номер телефона и/или пароль";
    public const string ProductCategoryNameExists = "Категория с таким названием уже существует";
    public const string UniqueUsername = "Введённое имя пользователя уже используется";
    public const string AccountLockout = "Аккаунт заблокирован";

}
