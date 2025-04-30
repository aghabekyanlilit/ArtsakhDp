using ArtsakhApp.Application.FileBases;

namespace ArtsakhApp.Web.Endpoints.FileBases;

public static class DeleteFileBaseEndpoint
{
    public static async Task<IResult> ExecuteAsync(
        Guid id,
        IFileBaseService service,
        CancellationToken cancellationToken)
    {
        await service.DeleteFileBaseAsync(id, cancellationToken);
        return Results.NoContent();
    }
}
