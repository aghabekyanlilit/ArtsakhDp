using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Communities.Models.Queries;
public class GetPaginatedCommunitiesQuery : PaginatedQuery
{
    public Language Language { get; set; }
}
