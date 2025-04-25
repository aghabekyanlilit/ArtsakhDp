namespace ArtsakhApp.Domain.Entities;
public class PersonRelationship : BaseAuditableEntity
{
    public Guid FromPersonId { get; set; }
    public Person? FromPerson { get; set; }

    public Guid ToPersonId { get; set; }
    public Person? ToPerson { get; set; }

    public RelationshipType RelationshipType { get; set; }
    public Language Language { get; set; }  
}
