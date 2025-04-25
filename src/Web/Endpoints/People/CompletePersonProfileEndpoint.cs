using ArtsakhApp.Application.People.Models;
using ArtsakhApp.Application.People;

namespace ArtsakhApp.Web.Endpoints.People;
public static class CompletePersonProfileEndpoint
{
    public static async Task<IResult> ExecuteAsync(
        PersonExtendedRequest request,
        IPersonService service,
        CancellationToken cancellationToken)
    {
        await service.CompletePersonProfileAsync(request, cancellationToken);
        return Results.NoContent();
    }
}

