namespace ArtsakhApp.Application.PeopleFileBases.Models;
public class CreatePersonFileBaseRequest
{
    public Guid FileBaseId { get; set; }
    public Guid PersonId { get; set; }
}
