using ArtsakhApp.Application.People.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.PersonRelationships.Models;
public class UpdateFamilyMemberRequest
{
    public Guid ToPersonId { get; set; }
    public PersonDetailsRequest PersonRequest { get; set; }
    public RelationshipType RelationshipType { get; set; }
}
