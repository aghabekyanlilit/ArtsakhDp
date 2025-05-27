using ArtsakhApp.Application._Common.Models;

namespace ArtsakhApp.Application.Provinces.Models;
public class CreateProvinceRequest
{
    public Guid RepublicId { get; set; }
    public List<ContentRequest> ProvinceContents { get; set; }
}
