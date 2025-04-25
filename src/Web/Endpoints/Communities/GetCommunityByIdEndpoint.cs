using ArtsakhApp.Application.Communities;

namespace ArtsakhApp.Web.Endpoints.Communities;

public static class GetCommunityByIdEndpoint
{
    public static async Task<IResult> ExecuteAsync(
        Guid id,
        ICommunityService service,
        CancellationToken cancellationToken)
    {
        var result = await service.GetByIdAsync(id, cancellationToken);
        return result is not null ? Results.Ok(result) : Results.NotFound();
    }
}
