using ArtsakhApp.Application.Republics;

namespace ArtsakhApp.Web.Endpoints.Republics;

public class DisableRepublicEndpoint
{
    internal static async Task<IResult> ExecuteAsync(
        Guid id,
        IRepublicService republicService,
        CancellationToken cancellationToken)
    {
        await republicService.DisableAsync(id, cancellationToken);
        return Results.NoContent();
    }
}
