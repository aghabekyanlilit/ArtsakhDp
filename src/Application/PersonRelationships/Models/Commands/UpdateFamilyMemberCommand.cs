using ArtsakhApp.Application.People.Models.Commands.Shared;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.PersonRelationships.Models.Commands;
public class UpdateFamilyMemberCommand
{
    public Guid? FromPersonId { get; set; }
    public Guid ToPersonId { get; set; }
    public UpsertFamilyMemberCommand PersonRequest { get; set; }
    public RelationshipType RelationshipType { get; set; }
}
