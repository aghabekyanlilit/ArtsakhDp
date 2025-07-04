using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People.Models.Responses;
public class PersonTranslationResponse
{
    public Language Language { get; set; }
    public string Firstname { get; set; }
    public string Lastname { get; set; }
    public string Middlename { get; set; }
}

