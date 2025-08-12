namespace ArtsakhApp.Application.PersonRelationships.Models.Responses.Base;
public class FamilyMemberBaseResponse
{
    public Guid Id { get; set; }
    public string Firstname { get; set; }
    public string Lastname { get; set; }
    public DateTime Birthdate { get; set; }
}
