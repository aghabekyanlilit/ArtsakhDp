namespace ArtsakhApp.Application.PersonRelationships.Models.Queries;
public class GetFamilyMemberDetailByIdQuery
{
    public Guid? FromPersonId { get; set; }
    public Guid ToPersonId { get; set; }
}
