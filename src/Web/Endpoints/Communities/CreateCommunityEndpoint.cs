using ArtsakhApp.Application.Communities.Models;
using ArtsakhApp.Application.Communities;

namespace ArtsakhApp.Web.Endpoints.Communities;

public static class CreateCommunityEndpoint
{
    public static async Task<IResult> ExecuteAsync(
        CreateCommunityRequest request,
        ICommunityService service,
        CancellationToken cancellationToken)
    {
        var id = await service.CreateAsync(request, cancellationToken);
        return Results.Ok(id);
    }
}
