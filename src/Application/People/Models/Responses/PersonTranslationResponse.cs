using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People.Models.Responses;
public class PersonTranslationsResponse
{
    public Language PreferredLanguage { get; set; }

    public List<PersonTranslationResponse> Translations { get; set; }
}

public class PersonTranslationResponse
{
    public Language Language { get; set; }
    public string Firstname { get; set; }
    public string Lastname { get; set; }
    public string Middlename { get; set; }
}

