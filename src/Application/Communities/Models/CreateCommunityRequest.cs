using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Communities.Models;
public class CreateCommunityRequest
{
    public Guid ProvinceId { get; set; }
    public CommunityType CommunityType { get; set; }
    public List<ContentRequest> CommunityContents { get; set; }
}

