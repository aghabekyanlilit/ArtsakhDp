using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.PersonRelationships.Models.Commands;
public class UpdateRelationshipTypeCommand
{
    public Guid ToPersonId { get; set; }
    public RelationshipType RelationshipType { get; set; }
}
