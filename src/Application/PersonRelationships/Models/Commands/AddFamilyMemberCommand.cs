using ArtsakhApp.Application.People.Models.Commands.Shared;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.PersonRelationships.Models.Commands;
public class AddFamilyMemberCommand
{
    public Guid? OwnerPersonId { get; set; }
    public UpsertFamilyMemberCommand Person { get; set; }
    public RelationshipType RelationshipType { get; set; }
}

public class AttachFamilyMemberRequest
{
    public Guid? OwnerPersonId { get; set; }
    public Guid PersonId { get; set; }
    public RelationshipType RelationshipType { get; set; }
    public Language Language { get; set; }
}

