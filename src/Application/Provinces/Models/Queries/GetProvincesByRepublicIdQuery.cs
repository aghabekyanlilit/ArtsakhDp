using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Provinces.Models.Queries;
public class GetProvincesByRepublicIdQuery
{
    public Guid RepublicId { get; set; }
    public Language Language { get; set; }
}
