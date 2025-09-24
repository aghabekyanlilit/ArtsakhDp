using ArtsakhApp.Application.People.Models.Commands.Create;
using ArtsakhApp.Application.People.Models.Commands.Shared;

namespace ArtsakhApp.Application.People.Models.Commands.Update;
public class PersonDetailsCommand
{
    public PersonBasicCommand Basic { get; set; }
    public PersonIdentityInfo Identity { get; set; }
    public PersonAddressInfo Address { get; set; }
    public CommonExtraInfo Common { get; set; }
    public PersonSpecificExtraInfo Specific { get; set; }
}
