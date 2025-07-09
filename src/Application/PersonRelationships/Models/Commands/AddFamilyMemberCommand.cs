using ArtsakhApp.Application.People.Models.Commands.Create;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.PersonRelationships.Models.Commands;
public class AddFamilyMemberCommand
{
    public CreatePersonCommand Person { get; set; }
    public RelationshipType RelationshipType { get; set; }
}

public class AttachFamilyMemberRequest
{
    public Guid PersonId { get; set; }
    public RelationshipType RelationshipType { get; set; }
    public Language Language { get; set; }
}

