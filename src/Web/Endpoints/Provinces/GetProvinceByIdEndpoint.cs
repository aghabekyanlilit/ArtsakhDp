using ArtsakhApp.Application.Provinces;

namespace ArtsakhApp.Web.Endpoints.Provinces;

public static class GetProvinceByIdEndpoint
{
    public static async Task<IResult> ExecuteAsync(
        Guid id,
        IProvinceService service,
        CancellationToken cancellationToken)
    {
        var result = await service.GetByIdAsync(id, cancellationToken);
        return result is not null ? Results.Ok(result) : Results.NotFound();
    }
}
