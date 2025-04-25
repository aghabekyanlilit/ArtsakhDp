using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Application.Republics.Responses;
using ArtsakhApp.Web.Endpoints.Republics;
using System.Net.Mime;

namespace ArtsakhApp.Web.EndpointRegistrations;

public static class RepublicUris
{
    public const string CreateRepublic = "/republics/create";
    public const string UpdateRepublic = "/republics/update";
    public const string RepublicById = "/republics/{id:guid}";
    public const string PaginatedRepublics = "/republics/paginated";
    public const string PaginatedActiveRepublics = "/republics/active-paginated";
    public const string DisableRepublic = "/republics/disable/{id:guid}";
}

public static partial class EndpointRegistrations
{
    private const string RepublicGroupName = "Republics";
    public static void RegisterRepublicsEndpoints(this WebApplication app)
    {
        app.MapPost(RepublicUris.CreateRepublic, CreateRepublicEndpoint.ExecuteAsync)
            .WithName(nameof(RepublicUris.CreateRepublic))
            .WithTags(RepublicGroupName)
            .Produces<Guid>(contentType: MediaTypeNames.Application.Json);

        app.MapPut(RepublicUris.UpdateRepublic, UpdateRepublicEndpoint.ExecuteAsync)
            .WithName(nameof(RepublicUris.UpdateRepublic))
            .WithTags(RepublicGroupName)
            .Produces(StatusCodes.Status204NoContent)
            .RequireAuthorization();

        app.MapGet(RepublicUris.RepublicById, GetRepublicByIdEndpoint.ExecuteAsync)
            .WithName(nameof(RepublicUris.RepublicById))
            .WithTags(RepublicGroupName)
            .Produces<RepublicResponse>(contentType: MediaTypeNames.Application.Json)
            .Produces(StatusCodes.Status404NotFound)
            .RequireAuthorization();

        app.MapGet(RepublicUris.PaginatedRepublics, GetPaginatedRepublicsEndpoint.ExecuteAsync)
            .WithName(nameof(RepublicUris.PaginatedRepublics))
            .WithTags(RepublicGroupName)
            .Produces<PaginatedList<RepublicResponse>>()
            .RequireAuthorization();

        app.MapGet(RepublicUris.PaginatedActiveRepublics, GetPaginatedActiveRepublicsEndpoint.ExecuteAsync)
            .WithName(nameof(RepublicUris.PaginatedActiveRepublics))
            .WithTags(RepublicGroupName)
            .Produces<PaginatedList<RepublicResponse>>()
            .RequireAuthorization();

        app.MapPut(RepublicUris.DisableRepublic, DisableRepublicEndpoint.ExecuteAsync)
            .WithName(nameof(RepublicUris.DisableRepublic))
            .WithTags(RepublicGroupName)
            .Produces(StatusCodes.Status204NoContent)
            .RequireAuthorization();
    }
}
