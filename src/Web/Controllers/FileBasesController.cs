using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Application.FileBases;
using ArtsakhApp.Domain.Common;
using Microsoft.AspNetCore.Mvc;

namespace ArtsakhApp.Web.Controllers;

public class FileBasesController : ApiControllerBase
{
    private readonly IFileMetadataService _fileMetadataService;
    private readonly IFileStorageService _fileStorageService;

    public FileBasesController(IFileMetadataService fileMetadataService, IFileStorageService fileStorageService)
    {
        _fileMetadataService = fileMetadataService;
        _fileStorageService = fileStorageService;
    }

    [HttpGet("download/{id:guid}")]
    public async Task<IActionResult> DownloadFileBase(Guid id, CancellationToken cancellationToken)
    {
        var file = await _fileMetadataService.DownloadFileBaseAsync(id, cancellationToken);
        if (file is null)
        {
            return NotFound();
        }

        var content = await _fileStorageService.Download(file.Path);
        return File(content, file.ContentType, file.Filename);
    }

    [HttpGet("download-by-path")]
    public async Task<IActionResult> DownloadFileBaseByPath([FromQuery] string path, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return BadRequest("File path must be provided.");
        }

        var file = await _fileMetadataService.DownloadFileByPathAsync(path, cancellationToken);
        if (file is null)
        {
            return NotFound();
        }

        var content = await _fileStorageService.Download(file.Path);
        return File(content, file.ContentType, file.Filename);
    }
}
