using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.MovableProperties.Models.Queries;
public class GetCoOwnedMovablePropertiesQuery
{
    public Guid? PersonId { get; set; }
    public Language Language { get; set; }
}
