using ArtsakhApp.Application.FileMetadataEntries.Models.Commands;
using ArtsakhApp.Application.FileMetadataEntries.Models.Responses;
using ArtsakhApp.Application.ProfilePhotos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;

namespace ArtsakhApp.Web.Controllers;

[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
public class ProfilePhotoController(IProfilePhotoService profilePhotoService) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<FileMetadataResponse>> Get()
     {
        var result = await profilePhotoService.GetProfilePhotoAsync();
        return Ok(result);
    }

    [HttpPost]
    public async Task<ActionResult<FileMetadataResponse>> Upload([FromForm] IFormFile file, CancellationToken cancellationToken)
    {
        if (file == null || file.Length == 0)
            return BadRequest("Invalid file");

        var request = new CreateFileMetadataCommand
        {
            Stream = file.OpenReadStream(),
            Filename = file.FileName,
            ContentType = file.ContentType,
            Extenstion = Path.GetExtension(file.FileName),
            FileSize = file.Length
        };

        var result = await profilePhotoService.UploadProfilePhotoAsync(request, cancellationToken);
        return Ok(result);
    }

    [HttpPut]
    public async Task<ActionResult<FileMetadataResponse>> Change([FromForm] IFormFile file, CancellationToken cancellationToken)
    {
        if (file == null || file.Length == 0)
            return BadRequest("Invalid file");

        var request = new CreateFileMetadataCommand
        {
            Stream = file.OpenReadStream(),
            Filename = file.FileName,
            ContentType = file.ContentType,
            Extenstion = Path.GetExtension(file.FileName),
            FileSize = file.Length
        };

        var result = await profilePhotoService.ChangeProfilePhotoAsync(request, cancellationToken);
        return Ok(result);
    }

    [HttpDelete]
    public async Task<IActionResult> Delete(CancellationToken cancellationToken)
    {
        await profilePhotoService.DeleteProfilePhotoAsync(cancellationToken);
        return NoContent();
    }
}
