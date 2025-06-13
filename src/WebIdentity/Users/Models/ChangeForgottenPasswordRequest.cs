namespace ArtsakhApp.WebIdentity.Users.Models;

public class ChangeForgottenPasswordRequest
{
    public string Username { get; set; }
    public string SmsCode { get; set; }
    public string NewPassword { get; set; }
    public string ConfirmPassword { get; set; }
}
