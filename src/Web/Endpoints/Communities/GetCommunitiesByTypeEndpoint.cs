using ArtsakhApp.Application.Communities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Web.Endpoints.Communities;

public static class GetCommunitiesByTypeEndpoint
{
    public static async Task<IResult> ExecuteAsync(
        CommunityType communityType,
        ICommunityService service,
        CancellationToken cancellationToken)
    {
        var result = await service.GetByCommunityTypeAsync(communityType, cancellationToken);
        return Results.Ok(result);
    }
}
