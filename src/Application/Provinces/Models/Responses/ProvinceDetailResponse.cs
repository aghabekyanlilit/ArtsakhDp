using ArtsakhApp.Application._Common.Models;

namespace ArtsakhApp.Application.Provinces.Models.Responses;
public class ProvinceDetailResponse
{
    public Guid Id { get; set; }
    public Guid RepublicId { get; set; }
    public List<ContentRequest> ProvinceContents { get; set; }
}
