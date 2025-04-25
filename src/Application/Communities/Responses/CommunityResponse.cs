namespace ArtsakhApp.Application.Communities.Responses;
public class CommunityResponse
{
    public Guid Id { get; set; }
    public string? Name { get; set; }
    public Guid ProvinceId { get; set; }
    public DateTime? DisableTime { get; set; }
}
