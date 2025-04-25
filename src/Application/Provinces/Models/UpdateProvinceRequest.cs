namespace ArtsakhApp.Application.Provinces.Models;
public class UpdateProvinceRequest
{
    public Guid Id { get; set; }
    public string? Name { get; set; }
    public Guid RepublicId { get; set; }
}
