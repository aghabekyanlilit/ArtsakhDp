using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People.Models.Queries;
public class GetPersonByIdentityQuery
{
    public Language Language { get; set; }
    public string SocialCard { get; set; }
    public string Birthdate { get; set; }
    public Guid? AssetOwnerPersonId { get; set; }
}

