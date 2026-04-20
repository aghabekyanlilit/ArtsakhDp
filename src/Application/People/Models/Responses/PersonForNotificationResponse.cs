using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People.Models.Responses;
public class PersonForNotificationResponse
{
    public Guid PersonId { get; set; }
    public string FullName { get; set; }
    public string? SocialCard { get; set; }
    public DateTime? Birthdate { get; set; }
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public AddressResponse? RegistrationAddressResponse { get; set; }
    public AddressResponse? ResidentialAddressResponse { get; set; }
    public AddressResponse? BirthplaceResponse { get; set; }
    public VerificationStatus Status { get; set; }
    public SendingState? EmailState { get; set; }
    public SendingState? SmsState { get; set; }
    public SendingState? InAppState { get; set; }
}
