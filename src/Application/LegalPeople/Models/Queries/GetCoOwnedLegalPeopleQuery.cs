using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.LegalPeople.Models.Queries;
public class GetCoOwnedLegalPeopleQuery
{
    public Guid? PersonId { get; set; }
    public Language Language { get; set; }
}
