using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Application.Provinces.Responses;
using ArtsakhApp.Web.Endpoints.Provinces;
using System.Net.Mime;

namespace ArtsakhApp.Web.EndpointRegistrations;

public static class ProvinceUris
{
    public const string CreateProvince = "/provinces/create";
    public const string UpdateProvince = "/provinces/update";
    public const string ProvinceById = "/provinces/{id:guid}";
    public const string PaginatedProvinces = "/provinces/paginated";
    public const string PaginatedActiveProvinces = "/provinces/active-paginated";
    public const string ByRepublicId = "/provinces/by-republic/{republicId:guid}";
    public const string DisableProvince = "/provinces/disable/{id:guid}";
}

public static partial class ProvinceEndpoints
{
    private const string ProvinceGroupName = "Provinces";

    public static void RegisterProvinceEndpoints(this WebApplication app)
    {
        app.MapPost(ProvinceUris.CreateProvince, CreateProvinceEndpoint.ExecuteAsync)
            .WithName(nameof(ProvinceUris.CreateProvince))
            .WithTags(ProvinceGroupName)
            .Produces<Guid>(contentType: MediaTypeNames.Application.Json);

        app.MapPut(ProvinceUris.UpdateProvince, UpdateProvinceEndpoint.ExecuteAsync)
            .WithName(nameof(ProvinceUris.UpdateProvince))
            .WithTags(ProvinceGroupName)
            .Produces(StatusCodes.Status204NoContent)
            .RequireAuthorization();

        app.MapGet(ProvinceUris.ProvinceById, GetProvinceByIdEndpoint.ExecuteAsync)
            .WithName(nameof(ProvinceUris.ProvinceById))
            .WithTags(ProvinceGroupName)
            .Produces<ProvinceResponse>(contentType: MediaTypeNames.Application.Json)
            .Produces(StatusCodes.Status404NotFound)
            .RequireAuthorization();

        app.MapGet(ProvinceUris.PaginatedProvinces, GetPaginatedProvincesEndpoint.ExecuteAsync)
            .WithName(nameof(ProvinceUris.PaginatedProvinces))
            .WithTags(ProvinceGroupName)
            .Produces<PaginatedList<ProvinceResponse>>()
            .RequireAuthorization();

        app.MapGet(ProvinceUris.PaginatedActiveProvinces, GetPaginatedActiveProvincesEndpoint.ExecuteAsync)
            .WithName(nameof(ProvinceUris.PaginatedActiveProvinces))
            .WithTags(ProvinceGroupName)
            .Produces<PaginatedList<ProvinceResponse>>()
            .RequireAuthorization();

        app.MapGet(ProvinceUris.ByRepublicId, GetProvincesByRepublicIdEndpoint.ExecuteAsync)
            .WithName(nameof(ProvinceUris.ByRepublicId))
            .WithTags(ProvinceGroupName)
            .Produces<List<ProvinceResponse>>()
            .RequireAuthorization();

        app.MapPut(ProvinceUris.DisableProvince, DisableProvinceEndpoint.ExecuteAsync)
            .WithName(nameof(ProvinceUris.DisableProvince))
            .WithTags(ProvinceGroupName)
            .Produces(StatusCodes.Status204NoContent)
            .RequireAuthorization();
    }
}
