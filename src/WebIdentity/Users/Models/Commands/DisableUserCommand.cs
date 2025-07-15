namespace ArtsakhApp.WebIdentity.Users.Models.Commands;

public class DisableUserCommand
{
    public string UserId { get; set; }
    public string? Reason { get; set; }
}
