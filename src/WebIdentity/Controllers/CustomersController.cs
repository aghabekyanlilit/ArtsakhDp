using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Domain.Common;
using ArtsakhApp.WebIdentity.Customers;
using ArtsakhApp.WebIdentity.Customers.Models.Commands;
using ArtsakhApp.WebIdentity.Customers.Models.Queries;
using ArtsakhApp.WebIdentity.Customers.Models.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;

namespace ArtsakhApp.WebIdentity.Controllers;

//[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
public class CustomersController(ICustomerService customerService) : ApiControllerBase
{
    [HttpGet("by-registration-status")]
    [ProducesResponseType(typeof(PaginatedList<CustomerResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PaginatedList<CustomerResponse>>> GetUsersByRegistrationStatus(
        [FromQuery] GetUsersByRegistrationStatusQuery query,
        CancellationToken cancellationToken)
    {
        var result = await customerService.GetUsersByRegistrationStatusAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpPut("registration-status")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ChangeRegistrationStatus(
        [FromBody] ChangeRegistrationStatusCommand request,
        CancellationToken cancellationToken)
    {
        await customerService.ChangeRegistrationStatusAsync(request, cancellationToken);
        return NoContent();
    }
}
