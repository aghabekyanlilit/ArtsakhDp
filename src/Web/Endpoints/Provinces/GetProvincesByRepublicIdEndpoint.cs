using ArtsakhApp.Application.Provinces;

namespace ArtsakhApp.Web.Endpoints.Provinces;

public static class GetProvincesByRepublicIdEndpoint
{
    public static async Task<IResult> ExecuteAsync(
        Guid republicId,
        IProvinceService service,
        CancellationToken cancellationToken)
    {
        var result = await service.GetByRepublicIdAsync(republicId, cancellationToken);
        return Results.Ok(result);
    }
}
