using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Domain.Common;
using ArtsakhApp.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;
using WebIdentityCore.Controllers;
using WebIdentityCore.Models;

namespace ArtsakhApp.WebIdentity.Controllers;

[ApiExplorerSettings(IgnoreApi = true)]
[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
public class UserController(UserManager<User> userManager, ICurrentUser currentUser) : ApiControllerBase
{
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(UserInfoResponse), StatusCodes.Status200OK)]
    [HttpGet]
    public async Task<ActionResult<UserInfoResponse>> GetUserInfo()
    {
        if (string.IsNullOrWhiteSpace(currentUser.Id))
        {
            return BadRequest("user id is empty");
        }

        var user = await userManager.FindByIdAsync(currentUser.Id);

        return Ok(user);
    }
}
