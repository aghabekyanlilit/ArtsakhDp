namespace ArtsakhApp.Application.Identity.Auth.Models.Commands;

public class ValidatePasswordCommand
{
    public string Username { get; set; }
    public string CurrentPassword { get; set; }
}
