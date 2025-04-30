using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Application.FileBases;

namespace ArtsakhApp.Web.Endpoints.FileBases;

public static class DownloadFileBaseEndpoint
{
    public static async Task<IResult> ExecuteAsync(
        Guid id,
        IFileBaseService service,
        IFileService fileService,
        CancellationToken cancellationToken)
    {
        var file = await service.DownloadFileBaseAsync(id, cancellationToken);
        if (file is null)
            return Results.NotFound();

        var content = await fileService.Download(file.Path);
        return Results.File(content, file.ContentType, file.Filename);
    }
}
