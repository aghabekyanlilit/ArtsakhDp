using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.LegalPeople.Models.Queries;
public class GetPaginatedLegalPeopleQuery : PaginatedQuery
{
    public Language Language { get; set; }
}
