using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Lands.Models.Queries;
public class GetCoOwnedLandsQuery
{
    public Guid? PersonId { get; set; }
    public Language Language { get; set; }
}
