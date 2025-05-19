using ArtsakhApp.Application.Addresses.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People.Models;
public class FullPersonRequest
{
    public Language Language { get; set; }
    public string Firstname { get; set; }
    public string Lastname { get; set; }
    public string Middlename { get; set; }
    public string SocialCard { get; set; }
    public DateTime Birthdate { get; set; }
    public string PhoneNumber { get; set; }
    public string Email { get; set; }
    public IdentityDocumentType IdentityDocumentType { get; set; }
    public string IdentityDocumentNumber { get; set; }
    public DateTime DocumentIssueDate { get; set; }
    public DateTime DocumentExpiryDate { get; set; }
    public string DocumentIssuer { get; set; }
    public Gender Gender { get; set; }
    public bool AddressNotMatch { get; set; }
    public CreateAddressRequest RegistrationAddress { get; set; }
    public CreateAddressRequest ResidentialAddress { get; set; }
    public CreateAddressRequest Birthplace { get; set; }
    public string Education { get; set; }
    public string Degree { get; set; }
    public string Profession { get; set; }
    public string Occupation { get; set; }
    public string StudyInstitution { get; set; }
    public string HealthCondition { get; set; }
    public int DependentsCount { get; set; }
    public bool IsWillingToReturnToHomeland { get; set; }
    public string ReturnToHomelandComment { get; set; }
    public bool NeedsFinancialAssistance { get; set; }
    public string FinancialAssistanceNeedComment { get; set; }
    public bool IsWillingToProvideFinancialAssistance { get; set; }
    public string FinancialAssistanceOfferComment { get; set; }
    public bool HasPropertyInArtsakh { get; set; }
}
