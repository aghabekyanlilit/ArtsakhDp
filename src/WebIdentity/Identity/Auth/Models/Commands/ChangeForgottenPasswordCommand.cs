namespace ArtsakhApp.WebIdentity.Identity.Auth.Models.Commands;

public class ChangeForgottenPasswordCommand
{
    public string Username { get; set; }
    public string SmsCode { get; set; }
    public string NewPassword { get; set; }
    public string ConfirmPassword { get; set; }
}
