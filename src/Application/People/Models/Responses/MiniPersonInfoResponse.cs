using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People.Models.Responses;
public class MiniPersonInfoResponse
{
    public Guid Id { get; set; }
    public string Firstname { get; set; }
    public string Lastname { get; set; }
    public DateTime Birthdate { get; set; }
    public RelationshipType RelationshipType { get; set; }  
    public bool IsEditable { get; set; }
}
