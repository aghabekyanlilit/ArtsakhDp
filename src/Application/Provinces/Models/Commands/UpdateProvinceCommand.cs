using ArtsakhApp.Application._Common.Models;

namespace ArtsakhApp.Application.Provinces.Models.Commands;
public class UpdateProvinceCommand
{
    public Guid Id { get; set; }
    public Guid RepublicId { get; set; }
    public List<ContentRequest> ProvinceContents { get; set; }
}
