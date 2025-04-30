using ArtsakhApp.Application.FileBases.Models;
using ArtsakhApp.Application.FileBases;
using Microsoft.AspNetCore.Mvc;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Web.Endpoints.FileBases;

public static class CreateFileBaseEndpoint
{
    public static async Task<IResult> ExecuteAsync(
        [FromForm] IFormFile file, 
        FileType fileType,
        IFileBaseService service,
        CancellationToken cancellationToken)
    {
        var request = new CreateFileBaseRequest
        {
            Stream = file.OpenReadStream(),
            Filename = file.FileName,
            ContentType = file.ContentType,
            Extenstion = Path.GetExtension(file.FileName),
            FileSize = file.Length,
            FileType = fileType
        };

        var id = await service.CreateFileBaseAsync(request, cancellationToken);
        return Results.Ok(id);
    }
}

