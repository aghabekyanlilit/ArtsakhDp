using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.People;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;
using ArtsakhApp.WebIdentity.Employees.EmployeePermissions;
using ArtsakhApp.WebIdentity.Identity.Registration.Models.Commands;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ArtsakhApp.WebIdentity.Identity.Registration;

public class RegistrationService(
    IPersonService personService,
    IApplicationDbContext context,
    UserManager<User> userManager,
    IEmployeePermissionService employeePermissionService) : IRegistrationService
{
    public async Task<string> RegisterAsync(RegistrationCommand request, CancellationToken cancellationToken)
    {
        await context.BeginTransactionAsync();

        var personId = await personService.StartPersonProfileAsync(request, cancellationToken);

        var existingUser = await context.Users
           .Where(u => u.PersonId == personId)
           .FirstOrDefaultAsync(cancellationToken);

        if (existingUser != null)
        {
            throw new InvalidOperationException("A user with this person profile already exists.");
        }

        var user = await CreateUserWithDefaultRoleAsync(
            request.Email,
            request.CountryCode ?? string.Empty,
            request.PhoneNumber,
            request.Password,
            personId,
            request.Language,
            cancellationToken
        );

        await userManager.SetTwoFactorEnabledAsync(user, true);

        await context.CommitTransactionAsync();

        return user.Id;
    }

    public async Task<string> RegisterEmployeeAsync(RegisterEmployeeCommand request, CancellationToken cancellationToken)
    {
        await context.BeginTransactionAsync();

        var personId = await personService.StartPersonProfileAsync(request, cancellationToken);

        var user = await CreateUserWithDefaultRoleAsync(
            request.Email,
            request.CountryCode ?? string.Empty,
            request.PhoneNumber,
            request.Password,
            personId,
            request.Language,
            cancellationToken
        );

        var roleAssignResult = await userManager.AddToRoleAsync(user, request.Role);

        if (!roleAssignResult.Succeeded)
        {
            var errors = string.Join(", ", roleAssignResult.Errors.Select(e => e.Description));

            throw new RestApiResponseException(errors);
        }

        if (request.Role == Roles.Secretary && request.Permissions?.Count > 0)
        {
            throw new RestApiResponseException("Secretary role is not allowed to have any permissions.");
        }

        if (request.Permissions?.Count > 0)
        {
            employeePermissionService.ValidatePermissions(request.Permissions);

            var permissions = employeePermissionService.CreatePermissions(request.Permissions, user.Id);
            context.EmployeePermissions.AddRange(permissions);
        }

        await userManager.SetTwoFactorEnabledAsync(user, true);

        await context.CommitTransactionAsync();

        return user.Id;
    }

    private async Task<User> CreateUserWithDefaultRoleAsync(string email, string countryCode, string phoneNumber, string password, Guid personId, Language language, CancellationToken cancellationToken)
    {
        var user = new User
        {
            Id = Guid.NewGuid().ToString(),
            Email = email,
            UserName = $"{countryCode}{phoneNumber.Replace(" ", "")}",
            CountryCode = countryCode,
            PhoneNumber = phoneNumber,
            PersonId = personId,
            RegistrationStatus = RegistrationStatus.InitialProfileCompleted,
            PreferredLanguage = language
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
}
