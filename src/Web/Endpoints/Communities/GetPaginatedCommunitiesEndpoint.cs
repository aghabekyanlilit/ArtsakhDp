using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Application.Communities;

namespace ArtsakhApp.Web.Endpoints.Communities;

public static class GetPaginatedCommunitiesEndpoint
{
    public static async Task<IResult> ExecuteAsync(
        [AsParameters] PaginatedQuery query,
        ICommunityService service,
        CancellationToken cancellationToken)
    {
        var result = await service.GetAllPaginatedAsync(query, cancellationToken);
        return Results.Ok(result);
    }
}

