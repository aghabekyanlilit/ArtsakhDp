using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Buildings.Models;
public class GetPaginatedBuildingsQuery : PaginatedQuery
{
    public Language Language { get; set; }
}
