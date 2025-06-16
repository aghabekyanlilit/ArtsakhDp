using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.WebIdentity.Customers.Models.Commands;

public class ChangeRegistrationStatusCommand
{
    public string UserId { get; set; }
    public RegistrationStatus RegistrationStatus { get; set; }
}
