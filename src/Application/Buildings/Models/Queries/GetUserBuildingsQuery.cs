using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Buildings.Models.Queries;
public class GetUserBuildingsQuery
{
    public Guid? PersonId { get; set; }
    public Guid? LegalPersonId { get; set; }
    public Language Language { get; set; }
}
