using ArtsakhApp.Application.Addresses.Responses;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.WebIdentity.Identity.Users.Responses;

public class CustomerResponse
{
    public string UserId { get; set; }
    public Guid PersonId { get; set; }
    public string FullName { get; set; }
    public string? SocialCard { get; set; }
    public IdentityDocumentType? IdentityDocumentType { get; set; }
    public string? IdentityDocumentNumber { get; set; }
    public DateTime? Birthdate { get; set; }
    public AddressBrief? RegistrationBrief { get; set; }
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public RegistrationStatus RegistrationStatus { get; set; }
}
