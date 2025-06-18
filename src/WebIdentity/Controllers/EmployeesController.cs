using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Domain.Common;
using ArtsakhApp.WebIdentity.Employees;
using ArtsakhApp.WebIdentity.Identity.Registration;
using Microsoft.AspNetCore.Mvc;
using ArtsakhApp.WebIdentity.Identity.Registration.Models.Commands;
using ArtsakhApp.WebIdentity.Employees.Models.Commands;
using ArtsakhApp.WebIdentity.Employees.Models.Responses;
using ArtsakhApp.WebIdentity.Employees.EmployeePermissions.Models.Responses;
using ArtsakhApp.WebIdentity.Employees.EmployeePermissions.Models.Queries;
using Microsoft.AspNetCore.Authorization;
using OpenIddict.Validation.AspNetCore;

namespace ArtsakhApp.WebIdentity.Controllers;

[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
public class EmployeesController(
    IEmployeeService employeeService,
    ICurrentUserService currentUserService,
    IRegistrationService registrationService) : ApiControllerBase
{
    [HttpPost("register-employee")]
    [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RegisterEmployee([FromBody] RegisterEmployeeCommand request, CancellationToken cancellationToken)
    {
        var userId = await registrationService.RegisterEmployeeAsync(request, cancellationToken);
        return Ok(userId);
    }

    [HttpPut]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UpdateEmployeeAsync([FromBody] UpdateEmployeeCommand updateRequest, CancellationToken cancellationToken)
    {
        await employeeService.UpdateEmployeeAsync(updateRequest, cancellationToken);
        return NoContent();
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

        var permissions = await employeeService.GetPermissionsByEmployeeIdAsync(currentUserService.Id, cancellationToken);
        return Ok(permissions);
    }

    [HttpGet("{userId}")]
    [ProducesResponseType(typeof(EmployeeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetEmployeeById(string userId, CancellationToken cancellationToken)
    {
        var employee = await employeeService.GetEmployeeByIdAsync(userId, cancellationToken);
        return employee is not null ? Ok(employee) : NotFound();
    }

    [HttpGet("paginated-list")]
    [ProducesResponseType(typeof(PaginatedList<UserResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetUsers([FromQuery] GetEmployeesByDisabledStatusQuery query, CancellationToken cancellationToken)
    {
        var users = await employeeService.GetEmployeesByDisabledStatusAsync(query, cancellationToken);
        return Ok(users);
    }

    [HttpPut("disable/{userId}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> DisableUser(string userId, CancellationToken cancellationToken)
    {
        await employeeService.DisableUserAsync(userId, cancellationToken);
        return NoContent();
    }

    [HttpPut("restore/{userId}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RestoreUser(string userId, CancellationToken cancellationToken)
    {
        await employeeService.RestoreUserAsync(userId, cancellationToken);
        return NoContent();
    }

    [HttpPut("{userId}/approve")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ApproveUser(string userId, CancellationToken cancellationToken)
    {
        await employeeService.ApproveUserAsync(userId, cancellationToken);
        return NoContent();
    }

    [HttpPut("{userId}/reject")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RejectUser(string userId, CancellationToken cancellationToken)
    {
        await employeeService.RejectUserAsync(userId, cancellationToken);
        return NoContent();
    }
}

