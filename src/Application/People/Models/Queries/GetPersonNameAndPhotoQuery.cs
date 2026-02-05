using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People.Models.Queries;

public class GetPersonNameAndPhotoQuery
{
    public Guid PersonId { get; set; }
    public Language Language { get; set; }
}
