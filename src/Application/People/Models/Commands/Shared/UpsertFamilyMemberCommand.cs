using ArtsakhApp.Application.People.Models.Commands.Create;

namespace ArtsakhApp.Application.People.Models.Commands.Shared;
public class UpsertFamilyMemberCommand
{
    public PersonBasicCommand Basic { get; set; }
    public PersonIdentityInfo Identity { get; set; }
    public PersonAddressInfo Address { get; set; }
    public CommonExtraInfo Common { get; set; }
}
