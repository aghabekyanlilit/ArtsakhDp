using ArtsakhApp.Application.People.Models.Commands.Create;
using ArtsakhApp.Application.People.Models.Commands.Shared;

namespace ArtsakhApp.Application.CoOwners.Models.Commands.Update;
public class UpdateCoOwnerCommand
{
    public Guid Id { get; set; }
    public PersonBasicCommand Basic { get; set; }
    public CoOwnerIdentityInfo Identity { get; set; }
}
