using ArtsakhApp.Application.Provinces.Models;
using ArtsakhApp.Application.Provinces;

namespace ArtsakhApp.Web.Endpoints.Provinces;

public static class CreateProvinceEndpoint
{
    public static async Task<IResult> ExecuteAsync(
        CreateProvinceRequest request,
        IProvinceService service,
        CancellationToken cancellationToken)
    {
        var id = await service.CreateAsync(request, cancellationToken);
        return Results.Ok(id);
    }
}
