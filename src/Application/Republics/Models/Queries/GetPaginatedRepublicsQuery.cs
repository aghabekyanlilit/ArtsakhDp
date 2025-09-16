using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Republics.Models.Queries;
public class GetPaginatedRepublicsQuery : PaginatedQuery
{
    public Language Language { get; set; }
    public RepublicFilter Filter { get; set; }
}

public enum RepublicFilter
{
    All,
    ExcludeArtsakh,
    OnlyArtsakh
}
