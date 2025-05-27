using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.LegalPeople.Models;
public class GetPaginatedLegalPeopleQuery : PaginatedQuery
{
    public Language Language { get; set; }
}
