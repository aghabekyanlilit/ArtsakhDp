namespace ArtsakhApp.WebIdentity.Identity.Auth.Models.Commands;

public class ResetPasswordCommand
{
    public string UserId { get; set; }
    public string NewPassword { get; set; }
}
