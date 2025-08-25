using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Buildings.Models.Queries;
public class GetFamilyBuildingsQuery
{
    public Guid HeadPersonId { get; set; }
    public Language Language { get; set; }
}
