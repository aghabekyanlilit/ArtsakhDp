using ArtsakhApp.Application.Statistics;
using ArtsakhApp.Application.Statistics.Models.Responses;
using ArtsakhApp.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;

namespace ArtsakhApp.Web.Controllers;

[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Policy = Policies.EmployeeOnly)]
public class StatisticsController(IStatisticsService statisticsService) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<StatisticsResponse>> GetStatistics(CancellationToken cancellationToken)
    {
        var result = await statisticsService.GetStatisticsAsync(cancellationToken);
        return Ok(result);
    }
}
