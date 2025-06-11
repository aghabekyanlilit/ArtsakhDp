using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Application.FileMetadataEntries;
using ArtsakhApp.Application.People.Models;
using ArtsakhApp.Domain.Common;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.WebIdentity._Common.Models;
using ArtsakhApp.WebIdentity.Identity.Registration;
using ArtsakhApp.WebIdentity.Identity.Registration.Models;
using ArtsakhApp.WebIdentity.Identity.Users;
using ArtsakhApp.WebIdentity.Identity.Users.Models;
using ArtsakhApp.WebIdentity.Identity.Users.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;
using Quartz.Util;

namespace ArtsakhApp.WebIdentity.Controllers;

//[ApiExplorerSettings(IgnoreApi = true)]
//[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
public class UserController(UserManager<User> userManager,
    ICurrentUserService currentUserService,
    IRegistrationService registrationService,
    IFileMetadataService fileMetadataService,
    IUserService userService) : ApiControllerBase
{
    [HttpPost("complete-profile")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CompleteProfile(
        [FromForm] PersonExtendedRequest request,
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

    [HttpPost("register-employee")]
    [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RegisterEmployee([FromBody] RegisterEmployeeRequest request, CancellationToken cancellationToken)
    {
        var userId = await registrationService.RegisterEmployeeAsync(request, cancellationToken);
        return Ok(userId);
    }

    [HttpGet("paginated-list")]
    [ProducesResponseType(typeof(PaginatedList<UserResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetUsers([FromQuery] GetUsersByDisabledStatusQuery query, CancellationToken cancellationToken)
    {
        var users = await userService.GetUsersByDisabledStatusAsync(query, cancellationToken);
        return Ok(users);
    }

    [HttpGet("permissions")]
    [ProducesResponseType(typeof(List<EmployeePermissionResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetCurrentUserPermissions(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(currentUserService.Id))
        {
            return BadRequest("Invalid user id.");
        }

        var permissions = await userService.GetPermissionsByEmployeeIdAsync(currentUserService.Id, cancellationToken);
        return Ok(permissions);
    }

    [HttpPut]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UpdateEmployeeAsync([FromBody] UpdateEmployeeRequest updateRequest, CancellationToken cancellationToken)
    {
        await userService.UpdateEmployeeAsync(updateRequest, cancellationToken);
        return NoContent();
    }

    [HttpPut("disable/{userId}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> DisableUser(string userId, CancellationToken cancellationToken)
    {
        await userService.DisableUserAsync(userId, cancellationToken);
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

    [HttpGet("{userId}")]
    [ProducesResponseType(typeof(EmployeeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetEmployeeById(string userId, CancellationToken cancellationToken)
    {
        var employee = await userService.GetEmployeeByIdAsync(userId, cancellationToken);
        return employee is not null ? Ok(employee) : NotFound();
    }

    [HttpPut("reset-password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        await userService.ResetPasswordAsync(request, cancellationToken);
        return NoContent();
    }

    [HttpPut("{userId}/approve")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ApproveUser(string userId, CancellationToken cancellationToken)
    {
        await userService.ApproveUserAsync(userId, cancellationToken);
        return NoContent();
    }

    [HttpPut("{userId}/reject")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RejectUser(string userId, CancellationToken cancellationToken)
    {
        await userService.RejectUserAsync(userId, cancellationToken);
        return NoContent();
    }

    [HttpGet("by-registration-status")]
    [ProducesResponseType(typeof(PaginatedList<CustomerResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PaginatedList<CustomerResponse>>> GetUsersByRegistrationStatus(
        [FromQuery] GetUsersByRegistrationStatusQuery query,
        CancellationToken cancellationToken)
    {
        var result = await userService.GetUsersByRegistrationStatusAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpPut("registration-status")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ChangeRegistrationStatus(
        [FromBody] ChangeRegistrationStatusRequest request,
        CancellationToken cancellationToken)
    {
        await userService.ChangeRegistrationStatusAsync(request, cancellationToken);
        return NoContent();
    }
}
