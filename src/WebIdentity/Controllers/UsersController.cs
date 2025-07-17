using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Application.FileMetadataEntries;
using ArtsakhApp.Application.People.Models.Commands.Shared;
using ArtsakhApp.Domain.Common;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;
using ArtsakhApp.WebIdentity._Common.Models;
using ArtsakhApp.WebIdentity.Users;
using ArtsakhApp.WebIdentity.Users.Models.Commands;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OpenIddict.Server.AspNetCore;
using OpenIddict.Validation.AspNetCore;
using static OpenIddict.Abstractions.OpenIddictConstants;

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
    public async Task<ActionResult<UserInfoResponse>> GetUserInfo(Language language)
    {
        if (string.IsNullOrWhiteSpace(currentUserService.Id))
            return BadRequest("User ID is missing.");

        var user = await userManager.Users
            .Include(u => u.Person)
                .ThenInclude(p => p.PersonTranslations)
            .FirstOrDefaultAsync(u => u.Id == currentUserService.Id);

        if (user == null)
        {
            return Challenge(
                authenticationSchemes: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme,
                properties: new AuthenticationProperties(new Dictionary<string, string?>
                {
                    [OpenIddictServerAspNetCoreConstants.Properties.Error] = Errors.InvalidToken,
                    [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] =
                        "The specified access token is bound to an account that no longer exists."
                }));
        }

        var langCode = LanguageHelper.ToCode(language);
        var roles = await userManager.GetRolesAsync(user);

        var firstName = TranslationHelper.GetLocalizedValue(user.Person?.PersonTranslations, langCode, t => t.Firstname);
        var lastName = TranslationHelper.GetLocalizedValue(user.Person?.PersonTranslations, langCode, t => t.Lastname);
        var middleName = TranslationHelper.GetLocalizedValue(user.Person?.PersonTranslations, langCode, t => t.Middlename);

        var userInfo = new UserInfoResponse(
            user.Id,
            user.PersonId,
            user.UserName ?? string.Empty,
            firstName,
            lastName,
            middleName,
            user.Person?.Birthdate,
            user.Email ?? string.Empty,
            [.. roles],
            user.EmailConfirmed,
            user.PhoneNumberConfirmed,
            user.HasVerificationProgress,
            user.PreferredLanguage
        );

        return Ok(userInfo);
    }

    [HttpPost("change-phone")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ChangePhoneNumber([FromBody] ChangePhoneNumberCommand request, CancellationToken cancellationToken)
    {
        await userService.ChangePhoneNumberAsync(request, cancellationToken);
        return Ok();
    }

    [HttpPost("change-email")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ChangeEmail([FromBody] ChangeEmailCommand request, CancellationToken cancellationToken)
    {
        await userService.ChangeEmailAsync(request, cancellationToken);
        return Ok();
    }

    [HttpPut("disable")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> DisableUser([FromBody] DisableUserCommand request, CancellationToken cancellationToken)
    {
        await userService.DisableUserAsync(request, cancellationToken);
        return NoContent();
    }

    [HttpPut("restore/{userId}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RestoreUser(string userId, CancellationToken cancellationToken)
    {
        await userService.RestoreUserAsync(userId, cancellationToken);
        return NoContent();
    }
}
