using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Communities.Models;
public class UpdateCommunityRequest
{
    public Guid Id { get; set; }
    public string Name { get; set; }
    public Guid ProvinceId { get; set; }
    public CommunityType CommunityType { get; set; }
    public Language Language { get; set; }
}
