using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Communities.Models.Queries;
public class GetCommunitiesByCommunityTypeQuery
{
    public CommunityType CommunityType { get; set; }
    public Language Language { get; set; }
}
