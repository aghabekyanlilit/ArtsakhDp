using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Communities.Models;
public class GetCommunitiesByCommunityTypeQuery
{
    public CommunityType CommunityType { get; set; }
    public Language Language { get; set; }
}
