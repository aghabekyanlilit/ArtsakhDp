using ArtsakhApp.Application.FileBases.Responses;
using ArtsakhApp.Web.Endpoints.FileBases;

namespace ArtsakhApp.Web.EndpointRegistrations;

public static class FileBaseUris
{
    public const string CreateFileBase = "/file-bases";
    public const string DeleteFileBase = "/file-bases/{id:guid}";
    public const string DownloadFileBase = "/file-bases/{id:guid}/download";
}

public static partial class FileBaseEndpoints
{
    private const string FileBaseGroupName = "FileBases";

    public static void RegisterFileBaseEndpoints(this WebApplication app)
    {
        app.MapPost(FileBaseUris.CreateFileBase, CreateFileBaseEndpoint.ExecuteAsync)
            .WithName(nameof(FileBaseUris.CreateFileBase))
            .WithTags(FileBaseGroupName)
            .Produces<Guid>()
            .DisableAntiforgery();

        app.MapDelete(FileBaseUris.DeleteFileBase, DeleteFileBaseEndpoint.ExecuteAsync)
            .WithName(nameof(FileBaseUris.DeleteFileBase))
            .WithTags(FileBaseGroupName);

        app.MapGet(FileBaseUris.DownloadFileBase, DownloadFileBaseEndpoint.ExecuteAsync)
            .WithName(nameof(FileBaseUris.DownloadFileBase))
            .WithTags(FileBaseGroupName)
            .Produces<DownloadFileResponse>();
    }
}

