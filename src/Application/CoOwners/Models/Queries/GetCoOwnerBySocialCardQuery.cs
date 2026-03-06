using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.CoOwners.Models.Queries;

public class GetCoOwnerBySocialCardQuery
{
    public Language Language { get; set; }
    public string SocialCard { get; set; }
    public string Birthdate { get; set; }
    public Guid? AssetOwnerPersonId { get; set; }
}

