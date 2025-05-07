using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Application.FileBases;
using Microsoft.AspNetCore.Mvc;
using WebIdentityCore.Controllers;

namespace ArtsakhApp.Web.Controllers;

public class FileBasesController : ApiControllerBase
{
    private readonly IFileBaseService _fileBaseService;
    private readonly IFileService _fileService;

    public FileBasesController(IFileBaseService fileBaseService, IFileService fileService)
    {
        _fileBaseService = fileBaseService;
        _fileService = fileService;
    }

    [HttpGet("download/{id:guid}")]
    public async Task<IActionResult> DownloadFileBase(Guid id, CancellationToken cancellationToken)
    {
        var file = await _fileBaseService.DownloadFileBaseAsync(id, cancellationToken);
        if (file is null)
        {
            return NotFound();
        }

        var content = await _fileService.Download(file.Path);
        return File(content, file.ContentType, file.Filename);
    }

    [HttpGet("download-by-path")]
    public async Task<IActionResult> DownloadFileBaseByPath([FromQuery] string path, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return BadRequest("File path must be provided.");
        }

        var file = await _fileBaseService.DownloadFileByPathAsync(path, cancellationToken);
        if (file is null)
        {
            return NotFound();
        }

        var content = await _fileService.Download(file.Path);
        return File(content, file.ContentType, file.Filename);
    }
}
