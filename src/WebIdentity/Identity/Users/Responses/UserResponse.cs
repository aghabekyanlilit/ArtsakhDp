namespace ArtsakhApp.WebIdentity.Identity.Users.Responses;

public class UserResponse
{
    public string Id { get; set; }
    public string Firstname { get; set; }
    public string Lastname { get; set; }
    public string Middlename { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Email { get; set; }
    public string? UserName { get; set; }
    public string Role { get; set; }
}
