using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Communities.Models;
public class CreateCommunityRequest
{
    public string? Name { get; set; }
    public Guid ProvinceId { get; set; }
    public CommunityType CommunityType { get; set; }
}

