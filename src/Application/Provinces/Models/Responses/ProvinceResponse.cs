namespace ArtsakhApp.Application.Provinces.Models.Responses;
public class ProvinceResponse
{
    public Guid Id { get; set; }
    public string? Name { get; set; }
    public Guid RepublicId { get; set; }
    public string? RepublicName { get; set; }
    public DateTimeOffset? DisableTime { get; set; }
}
