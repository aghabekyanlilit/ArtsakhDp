using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.PersonMerge.Models.Queries;
public class GetPersonMergeHistoriesQuery : PaginatedQuery
{
    public Language Language { get; set; }
}
