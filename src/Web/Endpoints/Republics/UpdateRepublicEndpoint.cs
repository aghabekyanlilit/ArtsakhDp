using ArtsakhApp.Application.Republics.Models;
using ArtsakhApp.Application.Republics;
using Microsoft.AspNetCore.Mvc;

namespace ArtsakhApp.Web.Endpoints.Republics;

public class UpdateRepublicEndpoint
{
    internal static async Task<IResult> ExecuteAsync(
        [FromBody] UpdateRepublicRequest request,
        IRepublicService republicService,
        CancellationToken cancellationToken)
    {
        if (request == null)
            return Results.BadRequest("Invalid request.");

        await republicService.UpdateAsync(request, cancellationToken);
        return Results.NoContent();
    }
}
