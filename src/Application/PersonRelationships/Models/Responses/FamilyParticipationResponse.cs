using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.PersonRelationships.Models.Responses;
public class FamilyParticipationResponse
{
    public Guid HeadId { get; set; }
    public string HeadFullName { get; set; } 
    public RelationshipType RelationshipType { get; set; }
}
