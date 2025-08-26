namespace ArtsakhApp.Application.PersonRelationships.Models.Responses.Base;
public class FamilyMemberBaseResponse
{
    public Guid Id { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public DateTime Birthdate { get; set; }
}
