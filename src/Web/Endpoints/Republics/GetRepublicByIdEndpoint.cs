using ArtsakhApp.Application.Republics;

namespace ArtsakhApp.Web.Endpoints.Republics;

public class GetRepublicByIdEndpoint
{
    internal static async Task<IResult> ExecuteAsync(
        Guid id,
        IRepublicService republicService,
        CancellationToken cancellationToken)
    {
        var republic = await republicService.GetByIdAsync(id, cancellationToken);
        return republic is null ? Results.NotFound() : Results.Ok(republic);
    }
}
