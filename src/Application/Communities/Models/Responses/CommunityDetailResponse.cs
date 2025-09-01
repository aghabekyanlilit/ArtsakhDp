using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Communities.Models.Responses;
public class CommunityDetailResponse
{
    public Guid Id { get; set; }
    public Guid ProvinceId { get; set; }
    public Guid RepublicId { get; set; }
    public CommunityType CommunityType { get; set; }
    public List<ContentRequest> CommunityContents { get; set; }
}
