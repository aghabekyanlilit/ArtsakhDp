using ArtsakhApp.Application.People.Models.Commands;

namespace ArtsakhApp.WebIdentity.Identity.Registration.Models.Commands;

public class RegistrationCommand : PersonBasicCommand
{
    public string Email { get; set; }
    public string Password { get; set; }
    public string? CountryCode { get; set; }
    public string PhoneNumber { get; set; }
}
