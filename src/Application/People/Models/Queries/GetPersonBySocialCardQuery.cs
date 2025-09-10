using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People.Models.Queries;
public class GetPersonBySocialCardQuery
{
    public Language Language { get; set; }
    public string SocialCard { get; set; }
    public string Birthdate { get; set; }
}

