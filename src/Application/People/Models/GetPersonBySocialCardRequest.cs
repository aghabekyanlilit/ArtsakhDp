using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People.Models;
public class GetPersonBySocialCardRequest
{
    public string SocialCard { get; set; }
    public Language Language { get; set; }
}

