using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Lands.Models.Queries;
public class GetPaginatedLandsQuery : PaginatedQuery
{
    public Language Language { get; set; }
}
