using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.News.Models.Queries;

public class GetPaginatedNewsByLanguageQuery : PaginatedQuery
{
    public Language Language { get; set; }
    public NewsState? State { get; set; }
    public NewsStatus? Status { get; set; }
}
