using ArtsakhApp.Application.Republics.Models;
using ArtsakhApp.Application.Republics;
using Microsoft.AspNetCore.Mvc;

namespace ArtsakhApp.Web.Endpoints.Republics;

public class CreateRepublicEndpoint
{
    internal static async Task<IResult> ExecuteAsync(
        [FromBody] CreateRepublicRequest request,
        IRepublicService republicService,
        CancellationToken cancellationToken)
    {
        if (request == null)
            return Results.BadRequest("Invalid request.");

        var id = await republicService.CreateAsync(request, cancellationToken);
        return Results.Ok(id);
    }
}
