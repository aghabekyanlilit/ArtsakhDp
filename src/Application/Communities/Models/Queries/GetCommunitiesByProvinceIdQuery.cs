using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Communities.Models.Queries;
public class GetCommunitiesByProvinceIdQuery : PaginatedQuery
{
    public Guid ProvinceId { get; set; }
    public Language Language { get; set; }
}
