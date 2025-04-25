using ArtsakhApp.Application.Communities.Models;
using ArtsakhApp.Application.Communities;

namespace ArtsakhApp.Web.Endpoints.Communities;

public static class UpdateCommunityEndpoint
{
    public static async Task<IResult> ExecuteAsync(
        UpdateCommunityRequest request,
        ICommunityService service,
        CancellationToken cancellationToken)
    {
        await service.UpdateAsync(request, cancellationToken);
        return Results.NoContent();
    }
}

