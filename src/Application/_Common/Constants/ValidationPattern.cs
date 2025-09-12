namespace ArtsakhApp.Application._Common.Constants;

public class ValidationPattern
{
    public const string SocialCard = @"^\d{10}$";
    public const string ArmLetters = @"^[Ա-Ֆա-և- ]+$";
    public const string Username = @"^[A-Za-z][a-z0-9]{5,14}$";
    public const string Password = @"^(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z0-9]).{8,32}$";
    public const string NamePattern = @"^[\p{L}\s-]+$";
}
