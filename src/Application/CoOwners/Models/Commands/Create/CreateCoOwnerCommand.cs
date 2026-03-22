using ArtsakhApp.Application.People.Models.Commands.Create;
using ArtsakhApp.Application.People.Models.Commands.Shared;

namespace ArtsakhApp.Application.CoOwners.Models.Commands.Create;
public class CreateCoOwnerCommand
{
    public PersonBasicCommand Basic { get; set; }
    public CoOwnerIdentityInfo Identity { get; set; }
}
