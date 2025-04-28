using ArtsakhApp.Application.People.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.PersonRelationships.Models;
public class AddFamilyMembersRequest
{
    public List<AddFamilyMemberRequest> FamilyMembers { get; set; }
}

public class AddFamilyMemberRequest
{
    public FullPersonRequest Person { get; set; }
    public RelationshipType RelationshipType { get; set; }
}
