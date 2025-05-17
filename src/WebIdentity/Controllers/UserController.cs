using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Domain.Common;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.WebIdentity._Common.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;

namespace ArtsakhApp.WebIdentity.Controllers;

[ApiExplorerSettings(IgnoreApi = true)]
[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
public class UserController(UserManager<User> userManager, ICurrentUserService currentUserService) : ApiControllerBase
{
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(UserInfoResponse), StatusCodes.Status200OK)]
    [HttpGet]
    public async Task<ActionResult<UserInfoResponse>> GetUserInfo()
    {
        if (string.IsNullOrWhiteSpace(currentUserService.Id))
        {
            return BadRequest("user id is empty");
        }

        var user = await userManager.FindByIdAsync(currentUserService.Id);

        return Ok(user);
    }
}
