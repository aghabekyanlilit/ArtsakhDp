using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Communities.Models.Responses;
public class CommunityResponse
{
    public Guid Id { get; set; }
    public string? Name { get; set; }
    public Guid ProvinceId { get; set; }
    public string? ProvinceName { get; set; }
    public Guid RepublicId { get; set; }
    public string? RepublicName { get; set; }
    public CommunityType CommunityType { get; set; }
    public DateTimeOffset? DisableTime { get; set; }
}
