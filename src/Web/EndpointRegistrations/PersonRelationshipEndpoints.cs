using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Web.Endpoints.PersonRelationships;

namespace ArtsakhApp.Web.EndpointRegistrations;
public static class PersonRelationshipUris
{
    public const string AddFamilyMember = "/person-relationships/family-member";
}

public static partial class PersonRelationshipEndpoints
{
    private const string PersonRelationshipGroupName = "PersonRelationships";

    public static void RegisterPersonRelationshipEndpoints(this WebApplication app)
    {
        app.MapPost(PersonRelationshipUris.AddFamilyMember, AddFamilyMemberEndpoint.ExecuteAsync)
            .WithName(nameof(PersonRelationshipUris.AddFamilyMember))
            .WithTags(PersonRelationshipGroupName)
            .Produces<Result>();
    }
}
