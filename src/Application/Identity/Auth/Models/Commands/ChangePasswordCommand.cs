namespace ArtsakhApp.Application.Identity.Auth.Models.Commands;

public class ChangePasswordCommand
{
    public string Username { get; set; }
    public string CurrentPassword { set; get; }
    public string NewPassword { get; set; }
    public string ConfirmPassword { get; set; }
}
