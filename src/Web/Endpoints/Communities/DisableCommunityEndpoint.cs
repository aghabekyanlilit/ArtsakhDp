using ArtsakhApp.Application.Communities;

namespace ArtsakhApp.Web.Endpoints.Communities;

public static class DisableCommunityEndpoint
{
    public static async Task<IResult> ExecuteAsync(
        Guid id,
        ICommunityService service,
        CancellationToken cancellationToken)
    {
        await service.DisableAsync(id, cancellationToken);
        return Results.NoContent();
    }
}
