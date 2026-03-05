using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Application.FileMetadataEntries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;

namespace ArtsakhApp.Web.Controllers;

//[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
public class FileMetadataEntriesController(IFileMetadataService fileMetadataService, IFileStorageService fileStorageService) : ApiControllerBase
{
    [HttpGet("download/{id:guid}")]
    public async Task<IActionResult> DownloadFileMetadata(Guid id, CancellationToken cancellationToken)
    {
        var file = await fileMetadataService.DownloadFileMetadataAsync(id, cancellationToken);
        if (file is null)
        {
            return NotFound();
        }

        var content = await fileStorageService.Download(file.Path);
        return File(content, file.ContentType, file.Filename);
    }

    [HttpGet("download-by-path/{*path}")]
    public async Task<IActionResult> DownloadFileMetadataByPath(string path, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return BadRequest("File path must be provided.");
        }

        var file = await fileMetadataService.DownloadFileByPathAsync(path, cancellationToken);
        if (file is null)
        {
            return NotFound();
        }

        var content = await fileStorageService.Download(file.Path);
        return File(content, file.ContentType, file.Filename);
    }
}
