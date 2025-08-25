using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.LegalPeople.Models.Queries;
public class GetFamilyLegalPeopleQuery
{
    public Guid HeadPersonId { get; set; }
    public Language Language { get; set; }
}
