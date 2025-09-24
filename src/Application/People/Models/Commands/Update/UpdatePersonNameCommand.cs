using ArtsakhApp.Application.People.Models.Commands.Shared;

namespace ArtsakhApp.Application.People.Models.Commands.Update;
public class UpdatePersonNameCommand
{
    public Guid PersonId { get; set; }
    public PersonNameInfo Name { get; set; }
}
