using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.WebIdentity.Users.Models;

public class ChangeRegistrationStatusRequest
{
    public string UserId { get; set; }
    public RegistrationStatus RegistrationStatus { get; set; }
}
