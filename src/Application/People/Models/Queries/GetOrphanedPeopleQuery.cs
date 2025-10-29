using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People.Models.Queries;
public class GetOrphanedPeopleQuery : PaginatedQuery
{
    public Language Language { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? MiddleName { get; set; }
    public string? SocialCard { get; set; }
    public string? BirthdateStart { get; set; }
    public string? BirthdateEnd { get; set; }
}
