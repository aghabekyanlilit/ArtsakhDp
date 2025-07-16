using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Application.FileMetadataEntries.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People.Models.Responses;
public class PersonDetailResponse
{
    public Language Language { get; set; }
    public string Firstname { get; set; }
    public string Lastname { get; set; }
    public string Middlename { get; set; }
    public bool IsLocalCitizen { get; set; }
    public string SocialCard { get; set; }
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
    public string? TribeName { get; set; }
    public VerificationStatus VerificationStatus { get; set; }
    public FileMetadataResponse? ProfilePhoto { get; set; }
    public List<FileMetadataResponse> PersonFiles { get; set; }
    public List<PersonTranslationResponse> PersonTranslations { get; set; }
}
