using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.Identity.Registration.Models;
using ArtsakhApp.Application.People;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.WebIdentity._Common.Models;
using ArtsakhApp.WebIdentity.Identity.Registration.Models;
using Microsoft.AspNetCore.Identity;

namespace ArtsakhApp.WebIdentity.Identity.Registration;

public class RegistrationService(
    IPersonService personService,
    IApplicationDbContext context,
    UserManager<User> userManager) : IRegistrationService
{
    public async Task<string> RegisterAsync(RegistrationRequest request, CancellationToken cancellationToken)
    {
        await context.BeginTransactionAsync();

        var personId = await personService.StartPersonProfileAsync(request, cancellationToken);

        var user = await CreateUserWithDefaultRoleAsync(
            request.Email,
            request.PhoneNumber,
            request.Password,
            personId,
            cancellationToken
        );

        await context.CommitTransactionAsync();

        return user.Id;
    }

    public async Task<string> RegisterEmployeeAsync(RegisterEmployeeRequest request, CancellationToken cancellationToken)
    {
        await context.BeginTransactionAsync();

        var personId = await personService.StartPersonProfileAsync(request, cancellationToken);

        var user = await CreateUserWithDefaultRoleAsync(
            request.Email,
            request.PhoneNumber,
            request.Password,
            personId,
            cancellationToken
        );

        var roleAssignResult = await userManager.AddToRoleAsync(user, request.Role);

        if (!roleAssignResult.Succeeded)
        {
            var errors = string.Join(", ", roleAssignResult.Errors.Select(e => e.Description));

            throw new RestApiResponseException(errors);
        }

        if (request.Role == Roles.Viewer && request.Permissions?.Count > 0)
        {
            throw new RestApiResponseException("Viewer role is not allowed to have any permissions.");
        }

        if (request.Permissions?.Count > 0)
        {
            ValidatePermissions(request.Permissions);

            var permissions = CreatePermissions(request.Permissions, user.Id);
            context.EmployeePermissions.AddRange(permissions);
        }

        await context.CommitTransactionAsync();

        return user.Id;
    }

    private async Task<User> CreateUserWithDefaultRoleAsync(string email, string phoneNumber, string password, Guid personId, CancellationToken cancellationToken)
    {
        var user = new User
        {
            Id = Guid.NewGuid().ToString(),
            Email = email,
            UserName = phoneNumber.Replace(" ", ""),
            PhoneNumber = phoneNumber,
            PersonId = personId
        };

        var userCreationResult = await userManager.CreateAsync(user, password);
        if (!userCreationResult.Succeeded)
        {
            throw new InvalidOperationException("User creation failed.");
        }

        var roleAssignResult = await userManager.AddToRoleAsync(user, Roles.User);
        if (!roleAssignResult.Succeeded)
        {
            throw new InvalidOperationException("Failed to assign default role.");
        }

        return user;
    }


    private static List<EmployeePermission> CreatePermissions(IEnumerable<InformationActionPermissionDto> permissionsDto, string userId)
    {
        return [.. permissionsDto
            .Select(p => new EmployeePermission
            {
                UserId = userId,
                InformationType = p.InformationType,
                ActionType = p.ActionType
            })];
    }

    private void ValidatePermissions(List<InformationActionPermissionDto> permissions)
    {
        foreach (var permission in permissions)
        {
            if (!PermissionRules.AllowedPermissions.TryGetValue(permission.InformationType, out var allowedActions))
            {
                throw new RestApiResponseException($"Invalid InformationType: {permission.InformationType}");
            }

            if (!allowedActions.Contains(permission.ActionType))
            {
                throw new RestApiResponseException(
                    $"Action '{permission.ActionType}' is not allowed for '{permission.InformationType}'");
            }
        }
    }
}
