using ArtsakhApp.Application.People.Models.Commands.Create;

namespace ArtsakhApp.Application.CoOwners.Models.Commands.Create;
public class CreateCoOwnerCommand
{
    public PersonBasicCommand Basic { get; set; }
}
