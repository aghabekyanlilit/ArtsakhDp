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
    public string Firstname { get; set; }
    public string Lastname { get; set; }
    public string Middlename { get; set; }
}

