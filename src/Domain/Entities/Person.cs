using ArtsakhApp.Domain._Common.Interfaces;

namespace ArtsakhApp.Domain.Entities;
public class Person : BaseAuditableEntity, IVerifiableEntity
{
    public bool? IsLocalCitizen { get; set; }
    public string? SocialCard { get; set; }
    public bool? IsPreverified { get; set; }
    public DateTime Birthdate { get; set; }
    public IdentityDocumentType IdentityDocumentType { get; set; }
    public string? IdentityDocumentNumber { get; set; }
    public DateTime? DocumentIssueDate { get; set; }
    public DateTime? DocumentExpiryDate { get; set; }
    public string? DocumentIssuer { get; set; }
    public Gender? Gender { get; set; }
    public bool? AddressMatches { get; set; }

    public Guid? RegistrationAddressId { get; set; }
    public Address RegistrationAddress { get; set; }
    public Guid? ResidentialAddressId { get; set; }
    public Address ResidentialAddress { get; set; }
    public Guid? BirthplaceId { get; set; }
    public Address Birthplace { get; set; }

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
    public Guid? MergedToPersonId { get; set; }
    public Person? MergedToPerson { get; set; }

    public User? User { get; set; }
    public Guid? OwnerPersonId { get; set; }
    public Person? OwnerPerson { get; set; }
    public ICollection<PersonRelationship> RelationshipsFrom { get; set; }
    public ICollection<PersonRelationship> RelationshipsTo { get; set; }
    public ICollection<PersonFile> PersonFiles { get; set; }
    public ICollection<AssetCoOwnership> AssetCoOwnerships { get; set; }
    public ICollection<PersonTranslation> PersonTranslations { get; set; }
}

