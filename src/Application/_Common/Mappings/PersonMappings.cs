using ArtsakhApp.Application.People.Models.Commands.Shared;
using ArtsakhApp.Application.People.Models.Commands.Update;

namespace ArtsakhApp.Application._Common.Mappings;

public static class PersonMappings
{
    public static PersonDetailsCommand ToPersonDetails(this UpsertFamilyMemberCommand source)
        => new PersonDetailsCommand
        {
            Basic = source.Basic,
            Identity = source.Identity,
            Address = source.Address,
            Common = source.Common
        };
}

