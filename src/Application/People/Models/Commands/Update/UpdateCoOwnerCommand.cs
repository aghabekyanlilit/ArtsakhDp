using ArtsakhApp.Application.People.Models.Commands.Shared;

namespace ArtsakhApp.Application.People.Models.Commands.Update;
public class UpdateCoOwnerCommand : PersonBasicCommand
{
    public Guid Id { get; set; }
}
