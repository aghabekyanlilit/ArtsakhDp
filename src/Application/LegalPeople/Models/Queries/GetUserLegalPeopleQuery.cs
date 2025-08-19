using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.LegalPeople.Models.Queries;
public class GetUserLegalPeopleQuery
{
    public Guid? PersonId { get; set; }
    public Language Language { get; set; }
}
