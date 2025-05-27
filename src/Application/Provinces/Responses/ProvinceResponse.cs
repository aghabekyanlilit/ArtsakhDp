namespace ArtsakhApp.Application.Provinces.Responses;
public class ProvinceResponse
{
    public Guid Id { get; set; }
    public string? Name { get; set; }
    public Guid RepublicId { get; set; }
    public string? RepublicName { get; set; }
    public DateTime? DisableTime { get; set; }
}
