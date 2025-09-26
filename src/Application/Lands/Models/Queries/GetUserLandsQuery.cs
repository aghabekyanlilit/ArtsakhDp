using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Lands.Models.Queries;
public class GetUserLandsQuery
{
    public Guid? PersonId { get; set; }
    public Guid? LegalPersonId { get; set; }
    public Language Language { get; set; }
}
