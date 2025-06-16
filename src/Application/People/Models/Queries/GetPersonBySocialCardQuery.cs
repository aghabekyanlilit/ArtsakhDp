using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People.Models.Queries;
public class GetPersonBySocialCardQuery
{
    public string SocialCard { get; set; }
    public Language Language { get; set; }
}

