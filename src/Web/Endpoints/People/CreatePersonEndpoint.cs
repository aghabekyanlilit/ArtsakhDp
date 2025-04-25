using ArtsakhApp.Application.People.Models;
using ArtsakhApp.Application.People;

namespace ArtsakhApp.Web.Endpoints.People;

public static class CreatePersonEndpoint
{
    public static async Task<IResult> ExecuteAsync(
        FullPersonRequest request,
        IPersonService service,
        CancellationToken cancellationToken)
    {
        var id = await service.CreatePersonAsync(request, cancellationToken);
        return Results.Ok(id);
    }
}
