using ArtsakhApp.Application.Addresses.Models.Commands;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People.Models.Commands;
public class PersonDetailsCommand
{
    public Language Language { get; set; }
    public string Firstname { get; set; }
    public string Lastname { get; set; }
    public string Middlename { get; set; }
    public string Birthdate { get; set; }
    public IdentityDocumentType IdentityDocumentType { get; set; }
    public string IdentityDocumentNumber { get; set; }
    public string DocumentIssueDate { get; set; }
    public string DocumentExpiryDate { get; set; }
    public string DocumentIssuer { get; set; }
    public Gender Gender { get; set; }
    public bool AddressNotMatch { get; set; }
    public UpsertAddressCommand RegistrationAddress { get; set; }
    public UpsertAddressCommand ResidentialAddress { get; set; }
    public UpsertAddressCommand Birthplace { get; set; }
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
}
