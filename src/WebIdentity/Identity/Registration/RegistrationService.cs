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

        var user = await CreateUserAsync(request.Email, request.CountryCode, request.PhoneNumber, request.Password, personId, request.Language, cancellationToken);
        await AssignRoleAsync(user, Roles.User);

        await userManager.SetTwoFactorEnabledAsync(user, true);

        await context.CommitTransactionAsync();

        return user.Id;
    }

    public async Task<string> RegisterEmployeeAsync(RegisterEmployeeCommand request, CancellationToken cancellationToken)
    {
        await context.BeginTransactionAsync();

        var user = await CreateUserAsync(request.Email, request.CountryCode, request.PhoneNumber, request.Password, null, request.PreferredLanguage, cancellationToken);
        await AssignRoleAsync(user, request.Role);

        if (request.Role == Roles.Secretary && request.Permissions?.Count > 0)
        {
            throw new RestApiResponseException("Secretary role is not allowed to have any permissions.");
        }

        var employeeProfile = new EmployeeProfile
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            FirstName = request.FirstName,
            MiddleName = request.MiddleName,
            LastName = request.LastName
        };
        context.EmployeeProfiles.Add(employeeProfile);

        if (request.Permissions?.Count > 0)
        {
            employeePermissionService.ValidatePermissions(request.Permissions);

            var permissions = employeePermissionService.CreatePermissions(request.Permissions, employeeProfile.Id);
            context.EmployeePermissions.AddRange(permissions);
        }

        await userManager.SetTwoFactorEnabledAsync(user, true);

        await context.CommitTransactionAsync();

        return user.Id;
    }

    private async Task<User> CreateUserAsync(
        string email,
        string countryCode,
        string phoneNumber,
        string password,
        Guid? personId,
        Language language,
        CancellationToken cancellationToken)
    {
        var user = new User
        {
            Id = Guid.NewGuid().ToString(),
            Email = email,
            UserName = $"{countryCode}{phoneNumber.Replace(" ", "")}",
            CountryCode = countryCode,
            PhoneNumber = phoneNumber,
            PersonId = personId,
            PreferredLanguage = language
        };

        var userCreationResult = await userManager.CreateAsync(user, password);
        if (!userCreationResult.Succeeded)
        {
            var errors = string.Join(", ", userCreationResult.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"User creation failed: {errors}");
        }

        return user;
    }

    private async Task AssignRoleAsync(User user, string role)
    {
        var roleAssignResult = await userManager.AddToRoleAsync(user, role);
        if (!roleAssignResult.Succeeded)
        {
            var errors = string.Join(", ", roleAssignResult.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Failed to assign role '{role}': {errors}");
        }
    }
}
