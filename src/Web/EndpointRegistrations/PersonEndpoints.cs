using ArtsakhApp.Application.People.Responses;
using ArtsakhApp.Web.Endpoints.People;

namespace ArtsakhApp.Web.EndpointRegistrations;

public static class PersonUris
{
    public const string StartProfile = "/people/start-profile";
    public const string CompleteProfile = "/people/complete-profile";
    public const string Create = "/people";
    public const string BySocialCard = "/people/by-social-card/{socialCard}";
    public const string ByIdentifierNumber = "/people/by-identifier-number/{identifierNumber}";
    public const string EnsureLanguageFields = "/people/ensure-language/{personId:guid}/{language}";
}

public static partial class PersonEndpoints
{
    private const string PersonGroupName = "People";

    public static void RegisterPersonEndpoints(this WebApplication app)
    {
        app.MapPost(PersonUris.StartProfile, StartPersonProfileEndpoint.ExecuteAsync)
            .WithName(nameof(PersonUris.StartProfile))
            .WithTags(PersonGroupName)
            .Produces<Guid>();

        app.MapPost(PersonUris.CompleteProfile, CompletePersonProfileEndpoint.ExecuteAsync)
            .WithName(nameof(PersonUris.CompleteProfile))
            .WithTags(PersonGroupName)
            .Produces(StatusCodes.Status204NoContent)
            .RequireAuthorization();

        app.MapPost(PersonUris.Create, CreatePersonEndpoint.ExecuteAsync)
            .WithName(nameof(PersonUris.Create))
            .WithTags(PersonGroupName)
            .Produces<Guid>()
            .Produces(StatusCodes.Status400BadRequest)
            .RequireAuthorization();

        app.MapGet(PersonUris.BySocialCard, GetPersonBySocialCardEndpoint.ExecuteAsync)
            .WithName(nameof(PersonUris.BySocialCard))
            .WithTags(PersonGroupName)
            .Produces<PersonResponse>()
            .Produces(StatusCodes.Status404NotFound)
            .RequireAuthorization();

        app.MapGet(PersonUris.ByIdentifierNumber, GetPersonByIdentifierNumberEndpoint.ExecuteAsync)
            .WithName(nameof(PersonUris.ByIdentifierNumber))
            .WithTags(PersonGroupName)
            .Produces<PersonResponse>()
            .Produces(StatusCodes.Status404NotFound)
            .RequireAuthorization();
    }
}
