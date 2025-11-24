using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.PersonMerge.Models.Queries;
public class GetPersonMergeHistoriesQuery : PaginatedQuery
{
    public Language Language { get; set; }
    public string? SocialCard { get; set; }
    public string? OldSocialCard { get; set; }
    public string? PersonFirstName { get; set; }
    public string? PersonLastName { get; set; }
    public string? FromDate { get; set; }
    public string? ToDate { get; set; }
    public string? UserFirstName { get; set; }
    public string? UserLastName { get; set; }
    public string? UserEmail { get; set; }
}
