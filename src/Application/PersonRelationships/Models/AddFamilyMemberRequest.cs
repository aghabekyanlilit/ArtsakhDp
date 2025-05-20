using ArtsakhApp.Application.People.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.PersonRelationships.Models;
public class AddFamilyMemberRequest
{
    public FullPersonRequest Person { get; set; }
    public RelationshipType RelationshipType { get; set; }
}

public class AttachFamilyMemberRequest
{
    public Guid PersonId { get; set; }
    public RelationshipType RelationshipType { get; set; }
    public Language Language { get; set; }
}

