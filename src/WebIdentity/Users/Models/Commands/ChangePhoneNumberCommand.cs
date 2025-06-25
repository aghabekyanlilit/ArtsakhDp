namespace ArtsakhApp.WebIdentity.Users.Models.Commands;

public class ChangePhoneNumberCommand
{
    public string CountryCode { get; set; }
    public string NewPhoneNumber { get; set; }
}
