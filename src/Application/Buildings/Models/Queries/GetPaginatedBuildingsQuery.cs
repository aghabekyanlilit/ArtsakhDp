using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Buildings.Models.Queries;
public class GetPaginatedBuildingsQuery : PaginatedQuery
{
    public Language Language { get; set; }
}
