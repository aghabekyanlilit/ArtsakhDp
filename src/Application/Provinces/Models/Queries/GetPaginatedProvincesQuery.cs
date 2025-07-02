using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Provinces.Models.Queries;
public class GetPaginatedProvincesQuery : PaginatedQuery
{
    public Language Language { get; set; }
}
