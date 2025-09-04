using ArtsakhApp.Application.PersonFiles;
using ArtsakhApp.Application.PersonFiles.Models.Commands;
using Microsoft.AspNetCore.Mvc;

namespace ArtsakhApp.Web.Controllers;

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
