using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Application.FileMetadataEntries.Models.Responses;
using ArtsakhApp.Application.People.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People.Models.Responses.Base;
public class PersonDetailBaseResponse
{
    public Language Language { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string MiddleName { get; set; }
    public bool? IsLocalCitizen { get; set; }
    public string? SocialCard { get; set; }
    public DateTime Birthdate { get; set; }
    public IdentityDocumentType IdentityDocumentType { get; set; }
    public string? IdentityDocumentNumber { get; set; }
    public DateTime? DocumentIssueDate { get; set; }
    public DateTime? DocumentExpiryDate { get; set; }
    public string? DocumentIssuer { get; set; }
    public Gender? Gender { get; set; }
    public bool? AddressMatches { get; set; }
    public AddressResponse? RegistrationAddressResponse { get; set; }
    public AddressResponse? ResidentialAddressResponse { get; set; }
    public AddressResponse? BirthplaceResponse { get; set; }
    public string? Education { get; set; }
    public string? Degree { get; set; }
    public string? Profession { get; set; }
    public string? Occupation { get; set; }
    public string? StudyInstitution { get; set; }
    public string? HealthCondition { get; set; }
    public int? DependentsCount { get; set; }
    public bool? IsWillingToReturnToHomeland { get; set; }
    public string? ReturnToHomelandComment { get; set; }
    public bool? NeedsFinancialAssistance { get; set; }
    public string? FinancialAssistanceNeedComment { get; set; }
    public bool? IsWillingToProvideFinancialAssistance { get; set; }
    public string? FinancialAssistanceOfferComment { get; set; }
    public bool? HasPropertyInArtsakh { get; set; }
    public string? FatherTribeName { get; set; }
    public string? MotherTribeName { get; set; }
    public VerificationStatus VerificationStatus { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public List<FileMetadataResponse> PersonFiles { get; set; }
    public List<PersonTranslationResponse> PersonTranslations { get; set; }
}
