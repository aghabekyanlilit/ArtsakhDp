using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.WebIdentity.Customers.Models.Responses;

public class CustomerResponse
{
    public string UserId { get; set; }
    public Guid PersonId { get; set; }
    public string FullName { get; set; }
    public string? SocialCard { get; set; }
    public bool IsPreverified { get; set; }
    public IdentityDocumentType? IdentityDocumentType { get; set; }
    public string? IdentityDocumentNumber { get; set; }
    public DateTime? Birthdate { get; set; }
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public AddressResponse? RegistrationAddressResponse { get; set; }
    public UserProgressStatus Status { get; set; }
    public DateTime? DisableDate { get; set; }
    public string? DisableReason { get; set; }
}
