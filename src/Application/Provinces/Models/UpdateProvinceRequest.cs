using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Provinces.Models;
public class UpdateProvinceRequest
{
    public Guid Id { get; set; }
    public string Name { get; set; }
    public Guid RepublicId { get; set; }
    public Language Language { get; set; }
}
