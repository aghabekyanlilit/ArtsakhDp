using ArtsakhApp.Application.PersonFiles;
using ArtsakhApp.Application.PersonFiles.Models.Commands;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;

namespace ArtsakhApp.Web.Controllers;

[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]

public class PersonFilesController(
    IPersonFileService personFileService) : ApiControllerBase
{
    [HttpDelete]
    public async Task<IActionResult> Delete(
        [FromBody] DeletePersonFileCommand request,
        CancellationToken cancellationToken)
    {
        await personFileService.DeletePersonFileAsync(request, cancellationToken);
        return NoContent();   
    }
}
