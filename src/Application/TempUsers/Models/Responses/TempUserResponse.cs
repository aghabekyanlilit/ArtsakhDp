namespace ArtsakhApp.Application.TempUsers.Models.Responses;

public class TempUserResponse
{
    public string Id { get; set; }
    public bool EmailConfirmed { get; set; }
    public string Email { get; set; }
    public bool PhoneNumberConfirmed { get; set; }
    public string FullPhoneNumber { get; set; }
}
