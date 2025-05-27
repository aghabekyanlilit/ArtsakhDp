using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Republics.Models;
public class GetPaginatedRepublicsQuery : PaginatedQuery
{
    public Language Language { get; set; }
}
