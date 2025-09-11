using ArtsakhApp.Domain.Entities;

namespace ArtsakhApp.Application._Common.Extensions;
public static class PersonExtensions
{
    public static bool IsExclusiveUser(this Person person)
        => person.User != null;

    public static bool IsExclusiveFamilyMember(this Person person)
        => person.User == null && person.RelationshipsTo.Any();

    public static bool IsExclusiveCoOwner(this Person person)
        => person.User == null && !person.RelationshipsTo.Any() && person.AssetCoOwnerships.Any();
}

