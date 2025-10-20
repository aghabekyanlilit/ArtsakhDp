using ArtsakhApp.Application.PersonRelationships.Models.Responses.Base;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.PersonRelationships.Models.Responses;
public class FamilyMemberResponse : FamilyMemberBaseResponse
{
    public Guid PersonRelationshipId { get; set; }
    public RelationshipType RelationshipType { get; set; }
    public bool IsEditable { get; set; }
    public NotEditableReason NotEditableReason { get; set; }
    public bool IsRegisteredUser { get; set; }
}

public enum NotEditableReason
{
    None = 0,
    AlreadyRegistered = 1,
    VerificationInProgress = 2,
    VerificationUnderReview = 3,
    NotCreatedByCurrentUser = 4,
    PermissionDenied = 5
}
