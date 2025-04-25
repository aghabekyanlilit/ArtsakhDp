namespace ArtsakhApp.Application.Provinces.Models;
public class CreateProvinceRequest
{
    public string? Name { get; set; }
    public Guid RepublicId { get; set; }
}
