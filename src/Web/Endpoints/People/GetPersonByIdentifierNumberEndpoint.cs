using ArtsakhApp.Application.People;

namespace ArtsakhApp.Web.Endpoints.People;

public static class GetPersonByIdentifierNumberEndpoint
{
    public static async Task<IResult> ExecuteAsync(
        string identifierNumber,
        IPersonService service,
        CancellationToken cancellationToken)
    {
        var person = await service.GetByIdentifierNumberAsync(identifierNumber, cancellationToken);
        return person is not null ? Results.Ok(person) : Results.NotFound();
    }
}
