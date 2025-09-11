using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People.Models.Responses;
public class NonLocalCitizenResponse
{
    public Guid PersonId { get; set; }
    public string FullName { get; set; } // or other fields you need
    public string? SocialCard { get; set; }
    public bool IsPreverified { get; set; }
    public IdentityDocumentType? IdentityDocumentType { get; set; }
    public string? IdentityDocumentNumber { get; set; }
    public DateTime? Birthdate { get; set; }
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public AddressResponse? RegistrationAddressResponse { get; set; }
    public VerificationStatus Status { get; set; }
    public PersonType PersonType { get; set; }
}

public enum PersonType
{
    FamilyMember,
    CoOwner,
    User
}
