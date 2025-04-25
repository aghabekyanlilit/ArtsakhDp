using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Application.Provinces;

namespace ArtsakhApp.Web.Endpoints.Provinces;

public static class GetPaginatedProvincesEndpoint
{
    public static async Task<IResult> ExecuteAsync(
        [AsParameters] PaginatedQuery query,
        IProvinceService service,
        CancellationToken cancellationToken)
    {
        var result = await service.GetAllPaginatedAsync(query, cancellationToken);
        return Results.Ok(result);
    }
}
