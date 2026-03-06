using ArtsakhApp.Application.Identity.Registration;
﻿using ArtsakhApp.Application.ActionHistories;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.People.Commands;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;
using ArtsakhApp.Application.Employees.EmployeePermissions;
using ArtsakhApp.Application.Identity.Registration.Models.Commands;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ArtsakhApp.Infrastructure.Identity.Registration;

public class RegistrationService(
    IPersonCommandService personCommandService,
    IApplicationDbContext context,
    UserManager<User> userManager,
    IEmployeePermissionService employeePermissionService,
    IActionHistoryService actionHistoryService) : IRegistrationService
{
    public async Task<string> RegisterAsync(RegistrationCommand request, CancellationToken cancellationToken)
    {
        await context.BeginTransactionAsync();

        var (personId, socialCard, personCreated, personUpdated) =
               await personCommandService.StartPersonProfileAsync(request, cancellationToken);

        var existingUser = await context.Users
           .Where(u => u.PersonId == personId)
           .FirstOrDefaultAsync(cancellationToken);

        if (existingUser != null)
        {
            throw new InvalidOperationException("UserAlreadyExists");
        }

        var user = await CreateUserAsync(
            request.Email, 
            request.CountryCode, 
            request.PhoneNumber, 
            request.Password, 
            personId, 
            request.Name.Language, 
            cancellationToken);

        await AssignRoleAsync(user, Roles.Customer);

        user.HasAcceptedTerms = request.HasAcceptedTerms;

        await userManager.SetTwoFactorEnabledAsync(user, true);

        await context.CommitTransactionAsync();

        if (personCreated)
        {
            await actionHistoryService.CreateAsync(
                personId,
                EntityType.Person,
                HistoryEventType.Created,
                "PERSON_CREATED",
                socialCard,
                cancellationToken);
        }

        if (personUpdated)
        {
            var person = await context.People.FindAsync(personId);
            if (person != null)
            {
                person.OwnerPersonId = null;
                await context.SaveChangesAsync(cancellationToken);
            }

            await actionHistoryService.CreateAsync(
                personId,
                EntityType.Person,
                HistoryEventType.Updated,
                "PERSON_UPDATED",
                socialCard,
                cancellationToken);
        }

        await actionHistoryService.CreateAsync(
               entityId: Guid.Parse(user.Id),
               entityType: EntityType.User,
               eventType: HistoryEventType.Created,
               targetDisplayName: user.UserName,
               cancellationToken: cancellationToken
        );

        return user.Id;
    }

    public async Task<string> RegisterEmployeeAsync(RegisterEmployeeCommand request, CancellationToken cancellationToken)
    {
        await context.BeginTransactionAsync();

        var user = await CreateUserAsync(
            request.Email, 
            request.CountryCode, 
            request.PhoneNumber, 
            request.Password, 
            null, 
            request.Name.Language, cancellationToken);

        await AssignRoleAsync(user, request.Role);

        var employeeProfile = new EmployeeProfile
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            FirstName = request.Name.FirstName,
            MiddleName = request.Name.MiddleName,
            LastName = request.Name.LastName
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

        await actionHistoryService.CreateAsync(
               entityId: Guid.Parse(user.Id),
               entityType: EntityType.User,
               eventType: HistoryEventType.Created,
               targetDisplayName: user.UserName,
               cancellationToken: cancellationToken
        );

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
            var passwordErrors = userCreationResult.Errors.Where(e => e.Code.Contains("Password")).Select(e => e.Code);
            var otherErrors = userCreationResult.Errors.Where(e => !e.Code.Contains("Password")).Select(e => e.Code);

            string combinedErrors = string.Join(", ", otherErrors);
            if (passwordErrors.Any())
                combinedErrors = string.IsNullOrEmpty(combinedErrors) ? string.Join(", ", passwordErrors) : $"{combinedErrors}, {string.Join(", ", passwordErrors)}";

            throw new InvalidOperationException(combinedErrors);
        }
        return user;
    }

    private async Task AssignRoleAsync(User user, string role)
    {
        var roleAssignResult = await userManager.AddToRoleAsync(user, role);
        if (!roleAssignResult.Succeeded)
        {
            var errors = string.Join(", ", roleAssignResult.Errors.Select(e => e.Description));
            throw new InvalidOperationException(errors);
        }
    }
}
