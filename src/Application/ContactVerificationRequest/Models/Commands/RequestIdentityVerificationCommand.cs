using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.ContactVerificationRequest.Models.Commands;

public class RequestIdentityVerificationCommand
{
    public ContactType ChangeType { get; set; }
}
