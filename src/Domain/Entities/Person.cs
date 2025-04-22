namespace ArtsakhApp.Domain.Entities;
public class Person : BaseEntity
{
    public Dictionary<string, string>? Firstname { get; set; }
    public Dictionary<string, string>? Lastname { get; set; }
    public Dictionary<string, string>? Middlename { get; set; }
    public string? SocialCard { get; set; }
    public DateTime Birthdate { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Email { get; set; }
    public string? IdentifierNumber { get; set; }    
    public IdentityDocumentType IdentityDocumentType { get; set; }
    public string? IdentityDocumentNumber { get; set; }
    public DateTime DocumentIssueDate { get; set; }
    public DateTime DocumentExpiryDate { get; set; }
    public string? DocumentIssuer { get; set; }
    public Gender Gender { get; set; }
    //address
    public string? Education { get; set; }
    public string? Degree { get; set; }
    public string? Profession { get; set; }
    public string? Occupation { get; set; }
    public string? StudyInstitution { get; set; }
    public string? HealthCondition { get; set; }
    public int DependentsCount { get; set; }
    public bool IsWillingToReturnToHomeland { get; set; }
    public bool NeedsFinancialAssistance { get; set; }
    public bool IsWillingToProvideFinancialAssistance { get; set; }
    public bool HasPropertyInArtsakh { get; set; }
}

