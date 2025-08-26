using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.MovableProperties.Models.Queries;
public class GetFamilyMovablePropertiesQuery
{
    public Guid HeadPersonId { get; set; }
    public Language Language { get; set; }
}
