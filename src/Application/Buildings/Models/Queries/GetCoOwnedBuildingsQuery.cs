using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Buildings.Models.Queries;
public class GetCoOwnedBuildingsQuery
{
    public Guid? PersonId { get; set; }
    public Language Language { get; set; }
}
