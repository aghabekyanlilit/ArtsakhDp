using ArtsakhApp.Application.Provinces;

namespace ArtsakhApp.Web.Endpoints.Provinces;

public static class DisableProvinceEndpoint
{
    public static async Task<IResult> ExecuteAsync(
        Guid id,
        IProvinceService service,
        CancellationToken cancellationToken)
    {
        await service.DisableAsync(id, cancellationToken);
        return Results.NoContent();
    }
}
