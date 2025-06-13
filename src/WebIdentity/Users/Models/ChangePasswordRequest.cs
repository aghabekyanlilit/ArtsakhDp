namespace ArtsakhApp.WebIdentity.Users.Models;

public class ChangePasswordRequest
{
    public string Username { get; set; }
    public string CurrentPassword { set; get; }
    public string NewPassword { get; set; }
    public string ConfirmPassword { get; set; }
}
