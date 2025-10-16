using ArtsakhApp.Application.People;
using ArtsakhApp.Application.People.Models.Commands.UpsertTranslations;
using ArtsakhApp.Application.People.Models.Responses;
using ArtsakhApp.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArtsakhApp.Web.Controllers;

[Authorize]
public class TranslationsController(
    IPersonService personService) : ApiControllerBase
{
    [HttpPost("{personId:guid}/translations")]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UpsertPersonTranslations(
      Guid personId,
      [FromBody] List<PersonTranslationDto> translations,
      CancellationToken cancellationToken)
    {
        var command = new UpsertPersonTranslationsCommand
        {
            PersonId = personId,
            Translations = translations
        };

        await personService.UpsertPersonTranslationsAsync(command, cancellationToken);

        return NoContent();
    }


    [HttpGet("{personId:guid}/translations")]
    public async Task<ActionResult<PersonTranslationsResponse>> GetPersonTranslations(
        Guid personId,
        CancellationToken cancellationToken)
    {
        var translations = await personService.GetPersonTranslationsAsync(personId, cancellationToken);
        return Ok(translations);
    }
}
