using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People.Models.Responses;
public class PersonResponse
{
    public string UserId { get; set; }
    public Guid PersonId { get; set; }
    public string FullName { get; set; }
    public string? SocialCard { get; set; }
    public bool? IsPreverified { get; set; }
    public IdentityDocumentType? IdentityDocumentType { get; set; }
    public string? IdentityDocumentNumber { get; set; }
    public DateTime? Birthdate { get; set; }
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public AddressResponse? RegistrationAddressResponse { get; set; }
    public VerificationStatus Status { get; set; }
    public bool? IsDisabled { get; set; }
    public string? DisableReason { get; set; }
    public bool? LockoutEnabled { get; set; }
    public bool? MessageLockoutEnabled { get; set; }
    public bool IsUser { get; set; }
    public AccountStatus? AccountStatus { get; set; }
    public Guid? ConversationId { get; set; }
}
