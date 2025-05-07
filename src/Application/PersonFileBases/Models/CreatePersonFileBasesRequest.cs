namespace ArtsakhApp.Application.PersonFileBases.Models;
public class CreatePersonFileBasesRequest
{
    public Guid PersonId { get; set; }
    public List<Guid> FileBaseIds { get; set; }
}
