using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Lands.Models.Queries;
public class GetFamilyLandsQuery
{
    public Guid HeadPersonId { get; set; }
    public Language Language { get; set; }
}
