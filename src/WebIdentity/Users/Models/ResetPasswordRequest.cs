namespace ArtsakhApp.WebIdentity.Users.Models;

public class ResetPasswordRequest
{
    public string UserId { get; set; }
    public string NewPassword { get; set; }
}
