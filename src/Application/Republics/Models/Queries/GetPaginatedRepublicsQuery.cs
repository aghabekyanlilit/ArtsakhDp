using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Republics.Models.Queries;
public class GetPaginatedRepublicsQuery : PaginatedQuery
{
    public Language Language { get; set; }
    public bool ExcludeArtsakh { get; set; } = false;
}
