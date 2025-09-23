using ArtsakhApp.Application.People.Models.Commands.Create;

namespace ArtsakhApp.Application.CoOwners.Models.Commands.Update;
public class UpdateCoOwnerCommand
{
    public Guid Id { get; set; }
    public PersonBasicCommand Basic { get; set; }
}
