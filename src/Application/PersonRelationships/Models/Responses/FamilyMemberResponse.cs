using ArtsakhApp.Application.PersonRelationships.Models.Responses.Base;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.PersonRelationships.Models.Responses;
public class FamilyMemberResponse : FamilyMemberBaseResponse
{
    public RelationshipType RelationshipType { get; set; }
    public bool IsEditable { get; set; }
}
