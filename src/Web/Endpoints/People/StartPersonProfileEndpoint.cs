using ArtsakhApp.Application.People.Models;
using ArtsakhApp.Application.People;

namespace ArtsakhApp.Web.Endpoints.People;

public static class StartPersonProfileEndpoint
{
    public static async Task<IResult> ExecuteAsync(
        PersonBasicRequest request,
        IPersonService service,
        CancellationToken cancellationToken)
    {
        var id = await service.StartPersonProfileAsync(request, cancellationToken);
        return Results.Ok(id);
    }
}
