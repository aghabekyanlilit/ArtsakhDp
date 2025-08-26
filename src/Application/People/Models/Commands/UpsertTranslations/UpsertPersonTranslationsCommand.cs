using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People.Models.Commands.UpsertTranslations;
public class UpsertPersonTranslationsCommand
{
    public Guid PersonId { get; set; }
    public List<PersonTranslationDto> Translations { get; set; }
}

public class PersonTranslationDto
{
    public Language Language { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string MiddleName { get; set; }
}

