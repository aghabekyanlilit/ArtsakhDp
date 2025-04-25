using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Application.Republics;

namespace ArtsakhApp.Web.Endpoints.Republics;

public class GetPaginatedActiveRepublicsEndpoint
{
    internal static async Task<IResult> ExecuteAsync(
        int pageNumber,
        int pageSize,
        IRepublicService republicService,
        CancellationToken cancellationToken)
    {
        var result = await republicService.GetActivePaginatedAsync(new PaginatedQuery
        {
            PageNumber = pageNumber,
            PageSize = pageSize
        }, cancellationToken);

        return Results.Ok(result);
    }
}

