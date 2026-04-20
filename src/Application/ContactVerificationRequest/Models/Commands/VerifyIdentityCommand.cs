using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.ContactVerificationRequest.Models.Commands;

public class VerifyIdentityCommand
{
    public string Code { get; set; }
    public ContactType ChangeType { get; set; }
}
