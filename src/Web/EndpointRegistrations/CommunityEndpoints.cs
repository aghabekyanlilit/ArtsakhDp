using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Application.Communities.Responses;
using ArtsakhApp.Web.Endpoints.Communities;
using System.Net.Mime;

namespace ArtsakhApp.Web.EndpointRegistrations;

public static class CommunityUris
{
    public const string CreateCommunity = "/communities/create";
    public const string UpdateCommunity = "/communities/update";
    public const string CommunityById = "/communities/{id:guid}";
    public const string PaginatedCommunities = "/communities/paginated";
    public const string PaginatedActiveCommunities = "/communities/active-paginated";
    public const string ByProvince = "/communities/by-province/{provinceId:guid}";
    public const string ByType = "/communities/by-type/{communityType}";
    public const string DisableCommunity = "/communities/disable/{id:guid}";
}

public static partial class CommunityEndpoints
{
    private const string CommunityGroupName = "Communities";

    public static void RegisterCommunityEndpoints(this WebApplication app)
    {
        app.MapPost(CommunityUris.CreateCommunity, CreateCommunityEndpoint.ExecuteAsync)
            .WithName(nameof(CommunityUris.CreateCommunity))
            .WithTags(CommunityGroupName)
            .Produces<Guid>(contentType: MediaTypeNames.Application.Json);

        app.MapPut(CommunityUris.UpdateCommunity, UpdateCommunityEndpoint.ExecuteAsync)
            .WithName(nameof(CommunityUris.UpdateCommunity))
            .WithTags(CommunityGroupName)
            .Produces(StatusCodes.Status204NoContent)
            .RequireAuthorization();

        app.MapGet(CommunityUris.CommunityById, GetCommunityByIdEndpoint.ExecuteAsync)
            .WithName(nameof(CommunityUris.CommunityById))
            .WithTags(CommunityGroupName)
            .Produces<CommunityResponse>(contentType: MediaTypeNames.Application.Json)
            .Produces(StatusCodes.Status404NotFound)
            .RequireAuthorization();

        app.MapGet(CommunityUris.PaginatedCommunities, GetPaginatedCommunitiesEndpoint.ExecuteAsync)
            .WithName(nameof(CommunityUris.PaginatedCommunities))
            .WithTags(CommunityGroupName)
            .Produces<PaginatedList<CommunityResponse>>()
            .RequireAuthorization();

        app.MapGet(CommunityUris.PaginatedActiveCommunities, GetPaginatedActiveCommunitiesEndpoint.ExecuteAsync)
            .WithName(nameof(CommunityUris.PaginatedActiveCommunities))
            .WithTags(CommunityGroupName)
            .Produces<PaginatedList<CommunityResponse>>()
            .RequireAuthorization();

        app.MapGet(CommunityUris.ByProvince, GetCommunitiesByProvinceEndpoint.ExecuteAsync)
            .WithName(nameof(CommunityUris.ByProvince))
            .WithTags(CommunityGroupName)
            .Produces<List<CommunityResponse>>()
            .RequireAuthorization();

        app.MapGet(CommunityUris.ByType, GetCommunitiesByTypeEndpoint.ExecuteAsync)
            .WithName(nameof(CommunityUris.ByType))
            .WithTags(CommunityGroupName)
            .Produces<List<CommunityResponse>>()
            .RequireAuthorization();

        app.MapPut(CommunityUris.DisableCommunity, DisableCommunityEndpoint.ExecuteAsync)
            .WithName(nameof(CommunityUris.DisableCommunity))
            .WithTags(CommunityGroupName)
            .Produces(StatusCodes.Status204NoContent)
            .RequireAuthorization();
    }
}
