using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Provinces.Models.Commands;
public class UpdateProvinceCommand
{
    public Guid Id { get; set; }
    public string Name { get; set; }
    public Guid RepublicId { get; set; }
    public Language Language { get; set; }
}
