using ArtsakhApp.Application.People;

namespace ArtsakhApp.Web.Endpoints.People;

public static class GetPersonBySocialCardEndpoint
{
    public static async Task<IResult> ExecuteAsync(
        string socialCard,
        IPersonService service,
        CancellationToken cancellationToken)
    {
        var person = await service.GetBySocialCardAsync(socialCard, cancellationToken);
        return person is not null ? Results.Ok(person) : Results.NotFound();
    }
}
