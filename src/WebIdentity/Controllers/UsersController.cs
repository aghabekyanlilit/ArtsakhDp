using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Application.FileMetadataEntries;
using ArtsakhApp.Application.People.Models.Commands;
using ArtsakhApp.Domain.Common;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.WebIdentity._Common.Models;
using ArtsakhApp.WebIdentity.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;

namespace ArtsakhApp.WebIdentity.Controllers;

//[ApiExplorerSettings(IgnoreApi = true)]
[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
public class UsersController(UserManager<User> userManager,
    ICurrentUserService currentUserService,
    IFileMetadataService fileMetadataService,
    IUserService userService) : ApiControllerBase
{
    [HttpPost("complete-profile")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CompleteProfile(
        [FromForm] PersonExtendedCommand request,
        List<IFormFile> files,
        CancellationToken cancellationToken)
    {
        var fileMetadataRequests = fileMetadataService.PrepareFileMetadataEntriesRequests(files);

        await userService.CompleteUserProfileAsync(request, fileMetadataRequests, cancellationToken);
        return Ok();
    }

    [HttpGet]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(UserInfoResponse), StatusCodes.Status200OK)]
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
