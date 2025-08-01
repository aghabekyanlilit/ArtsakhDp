using ArtsakhApp.Application.People.Models.Responses.Base;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.PersonRelationships.Models.Responses;
public class FamilyMemberDetailResponse : PersonDetailBaseResponse
{
    public RelationshipType RelationshipType { get; set; }

    public FamilyMemberDetailResponse(PersonDetailBaseResponse baseResponse, RelationshipType relationshipType)
    {
        Language = baseResponse.Language;
        Firstname = baseResponse.Firstname;
        Lastname = baseResponse.Lastname;
        Middlename = baseResponse.Middlename;
        IsLocalCitizen = baseResponse.IsLocalCitizen;
        SocialCard = baseResponse.SocialCard;
        Birthdate = baseResponse.Birthdate;
        IdentityDocumentType = baseResponse.IdentityDocumentType;
        IdentityDocumentNumber = baseResponse.IdentityDocumentNumber;
        DocumentIssueDate = baseResponse.DocumentIssueDate;
        DocumentExpiryDate = baseResponse.DocumentExpiryDate;
        DocumentIssuer = baseResponse.DocumentIssuer;
        Gender = baseResponse.Gender;
        AddressMatches = baseResponse.AddressMatches;
        RegistrationAddressResponse = baseResponse.RegistrationAddressResponse;
        ResidentialAddressResponse = baseResponse.ResidentialAddressResponse;
        BirthplaceResponse = baseResponse.BirthplaceResponse;
        Education = baseResponse.Education;
        Degree = baseResponse.Degree;
        Profession = baseResponse.Profession;
        Occupation = baseResponse.Occupation;
        StudyInstitution = baseResponse.StudyInstitution;
        HealthCondition = baseResponse.HealthCondition;
        DependentsCount = baseResponse.DependentsCount;
        IsWillingToReturnToHomeland = baseResponse.IsWillingToReturnToHomeland;
        ReturnToHomelandComment = baseResponse.ReturnToHomelandComment;
        NeedsFinancialAssistance = baseResponse.NeedsFinancialAssistance;
        FinancialAssistanceNeedComment = baseResponse.FinancialAssistanceNeedComment;
        IsWillingToProvideFinancialAssistance = baseResponse.IsWillingToProvideFinancialAssistance;
        FinancialAssistanceOfferComment = baseResponse.FinancialAssistanceOfferComment;
        HasPropertyInArtsakh = baseResponse.HasPropertyInArtsakh;
        TribeName = baseResponse.TribeName;
        VerificationStatus = baseResponse.VerificationStatus;
        PersonFiles = baseResponse.PersonFiles;
        PersonTranslations = baseResponse.PersonTranslations;

        RelationshipType = relationshipType;
    }
}
