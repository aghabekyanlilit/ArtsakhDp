using ArtsakhApp.Application.Provinces.Models;
using ArtsakhApp.Application.Provinces;

namespace ArtsakhApp.Web.Endpoints.Provinces;

public static class UpdateProvinceEndpoint
{
    public static async Task<IResult> ExecuteAsync(
        UpdateProvinceRequest request,
        IProvinceService service,
        CancellationToken cancellationToken)
    {
        await service.UpdateAsync(request, cancellationToken);
        return Results.NoContent();
    }
}
