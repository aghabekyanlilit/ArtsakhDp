using ArtsakhApp.Application.Addresses.Models.Commands;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People.Models.Commands.Shared;
public class PersonDetailsCommand
{
    public Language Language { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string MiddleName { get; set; }
    public string Birthdate { get; set; }
    public bool IsLocalCitizen { get; set; }
    public string SocialCard { get; set; }
    public IdentityDocumentType IdentityDocumentType { get; set; }
    public string IdentityDocumentNumber { get; set; }
    public string DocumentIssueDate { get; set; }
    public string DocumentExpiryDate { get; set; }
    public string DocumentIssuer { get; set; }
    public Gender Gender { get; set; }
    public bool AddressMatches { get; set; }
    public UpsertAddressCommand? RegistrationAddress { get; set; }
    public UpsertAddressCommand? ResidentialAddress { get; set; }
    public UpsertAddressCommand? Birthplace { get; set; }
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
}
