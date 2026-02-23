using ArtsakhApp.Application.People.Models.Commands.Create;

namespace ArtsakhApp.Application.Identity.Registration.Models.Commands;

public class RegistrationCommand : PersonBasicCommand
{
    public string Email { get; set; }
    public string Password { get; set; }
    public string CountryCode { get; set; }
    public string PhoneNumber { get; set; }
    public bool HasAcceptedTerms { get; set; }
}
