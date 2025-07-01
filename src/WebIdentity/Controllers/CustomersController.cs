using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Domain.Common;
using ArtsakhApp.WebIdentity.Customers;
using ArtsakhApp.WebIdentity.Customers.Models.Queries;
using ArtsakhApp.WebIdentity.Customers.Models.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;

namespace ArtsakhApp.WebIdentity.Controllers;

[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
public class CustomersController(ICustomerService customerService) : ApiControllerBase
{
    [HttpGet("by-progress-status")]
    [ProducesResponseType(typeof(PaginatedList<CustomerResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PaginatedList<CustomerResponse>>> GetUsersByProgressStatus(
        [FromQuery] GetUsersByProgressStatusQuery query,
        CancellationToken cancellationToken)
    {
        var result = await customerService.GetUsersByProgressStatusAsync(query, cancellationToken);
        return Ok(result);
    }
}
