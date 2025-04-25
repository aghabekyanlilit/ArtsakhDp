using ArtsakhApp.Application.Communities;

namespace ArtsakhApp.Web.Endpoints.Communities;

public static class GetCommunitiesByProvinceEndpoint
{
    public static async Task<IResult> ExecuteAsync(
        Guid provinceId,
        ICommunityService service,
        CancellationToken cancellationToken)
    {
        var result = await service.GetByProvinceIdAsync(provinceId, cancellationToken);
        return Results.Ok(result);
    }
}
