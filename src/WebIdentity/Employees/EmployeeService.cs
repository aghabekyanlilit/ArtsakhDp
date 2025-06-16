using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.Common.Exceptions;
using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Application.Common.Mappings;
using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.People;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;
using ArtsakhApp.WebIdentity._Common.Helpers;
using ArtsakhApp.WebIdentity.Employees.EmployeePermissions;
using ArtsakhApp.WebIdentity.Employees.EmployeePermissions.Models.Queries;
using ArtsakhApp.WebIdentity.Employees.EmployeePermissions.Models.Responses;
using ArtsakhApp.WebIdentity.Employees.Models.Commands;
using ArtsakhApp.WebIdentity.Employees.Models.Responses;
using ArtsakhApp.WebIdentity.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OpenIddict.Abstractions;

namespace ArtsakhApp.WebIdentity.Employees;

public class EmployeeService(
    UserManager<User> userManager,
    IApplicationDbContext context,
    ICurrentUserService currentUserService,
    IOpenIddictTokenManager tokenManager,
    IPersonService personService,
    IEmployeePermissionService employeePermissionService) : IEmployeeService
{
    public async Task UpdateEmployeeAsync(UpdateEmployeeCommand request, CancellationToken cancellationToken)
    {
        await context.BeginTransactionAsync();

        var user = await userManager.Users
            .FirstOrDefaultAsync(u => u.Id == request.UserId, cancellationToken);

        if (user == null)
            throw new RestApiResponseException("User not found.");

        user.Email = request.Email;
        user.PhoneNumber = request.PhoneNumber;
        user.UserName = request.PhoneNumber.Replace(" ", "");

        if (user.PersonId != null)
            await personService.UpdateBasicInfoAsync((Guid)user.PersonId, null, request, cancellationToken);

        var currentRoles = await userManager.GetRolesAsync(user);
        var currentRole = currentRoles.FirstOrDefault(r => !string.Equals(r, Roles.User, StringComparison.OrdinalIgnoreCase))
                          ?? Roles.User;

        if (currentRole != request.Role)
        {
            if (!string.IsNullOrEmpty(currentRole))
                await userManager.RemoveFromRoleAsync(user, currentRole);

            var roleResult = await userManager.AddToRoleAsync(user, request.Role);
            if (!roleResult.Succeeded)
            {
                var errors = string.Join(", ", roleResult.Errors.Select(e => e.Description));
                throw new RestApiResponseException(errors);
            }
        }

        if (request.Role == Roles.Viewer && request.Permissions?.Count > 0)
        {
            throw new RestApiResponseException("Viewer role is not allowed to have any permissions.");
        }

        var existingPermissions = await context.EmployeePermissions
            .Where(p => p.UserId == user.Id)
            .ToListAsync(cancellationToken);

        context.EmployeePermissions.RemoveRange(existingPermissions);

        if (request.Permissions?.Count > 0)
        {
            employeePermissionService.ValidatePermissions(request.Permissions);
            var newPermissions = employeePermissionService.CreatePermissions(request.Permissions, user.Id);
            context.EmployeePermissions.AddRange(newPermissions);
        }

        await context.CommitTransactionAsync();
    }

    public async Task<List<EmployeePermissionResponse>> GetPermissionsByEmployeeIdAsync(string userId, CancellationToken cancellationToken)
    {
        return await context.EmployeePermissions
            .Where(p => p.UserId == userId)
            .GroupBy(p => p.InformationType)
            .Select(g => new EmployeePermissionResponse
            {
                InformationType = g.Key,
                ActionTypes = g.Select(p => p.ActionType).Distinct().ToList()
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<EmployeeResponse> GetEmployeeByIdAsync(string userId, CancellationToken cancellationToken)
    {
        var user = await userManager.Users
            .Include(u => u.Person)
                .ThenInclude(p => p.PersonTranslations)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new NotFoundException(nameof(User), userId);

        var role = (await userManager.GetRolesAsync(user))
            .FirstOrDefault(r => !string.Equals(r, Roles.User, StringComparison.OrdinalIgnoreCase));

        var permissions = await context.EmployeePermissions
         .Where(p => p.UserId == userId)
         .GroupBy(p => p.InformationType)
         .Select(g => new EmployeePermissionResponse
         {
             InformationType = g.Key,
             ActionTypes = g.Select(p => p.ActionType).Distinct().ToList()
         })
         .ToListAsync(cancellationToken);

        var (langEnum, firstFirstname) = TranslationHelper.GetFirstTranslationWithLanguage(user.Person?.PersonTranslations, t => t.Firstname);
        var (_, firstLastname) = TranslationHelper.GetFirstTranslationWithLanguage(user.Person?.PersonTranslations, t => t.Lastname);
        var (_, firstMiddlename) = TranslationHelper.GetFirstTranslationWithLanguage(user.Person?.PersonTranslations, t => t.Middlename);

        return new EmployeeResponse
        {
            Id = user.Id,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber,
            Role = role,
            Language = langEnum,
            Firstname = firstFirstname,
            Lastname = firstLastname,
            Middlename = firstMiddlename,
            IsLocalCitizen = user.Person?.IsLocalCitizen,
            SocialCard = user.Person?.SocialCard,
            Birthdate = user.Person?.Birthdate,
            Permissions = permissions
        };
    }

    public async Task<PaginatedList<UserResponse>> GetEmployeesByDisabledStatusAsync(GetEmployeesByDisabledStatusQuery query, CancellationToken cancellationToken)
    {
        var langCode = query.Language.ToCode();

        var usersQuery = from user in userManager.Users
                         join userRole in context.AspNetUserRoles on user.Id equals userRole.UserId into rolesGroup
                         where query.IsDisabled ? user.DisableDate != null : user.DisableDate == null
                         where rolesGroup.Count() > 1
                         select user;

        usersQuery = usersQuery
            .Include(u => u.Person)
                .ThenInclude(p => p.PersonTranslations);

        if (!string.IsNullOrWhiteSpace(query.Firstname))
        {
            usersQuery = usersQuery.Where(u =>
                u.Person != null &&
                u.Person.PersonTranslations.Any(t =>
                    t.Language == langCode && t.Firstname.Contains(query.Firstname)));
        }

        if (!string.IsNullOrWhiteSpace(query.Lastname))
        {
            usersQuery = usersQuery.Where(u =>
                u.Person != null &&
                u.Person.PersonTranslations.Any(t =>
                    t.Language == langCode && t.Lastname.Contains(query.Lastname)));
        }

        if (!string.IsNullOrWhiteSpace(query.Middlename))
        {
            usersQuery = usersQuery.Where(u =>
                u.Person != null &&
                u.Person.PersonTranslations.Any(t =>
                    t.Language == langCode && t.Middlename.Contains(query.Middlename)));
        }

        if (!string.IsNullOrWhiteSpace(query.PhoneNumber))
        {
            usersQuery = usersQuery.Where(u => u.PhoneNumber!.Contains(query.PhoneNumber));
        }

        if (!string.IsNullOrWhiteSpace(query.Email))
        {
            usersQuery = usersQuery.Where(u => u.Email!.Contains(query.Email));
        }

        if (query.Roles != null && query.Roles.Count > 0)
        {
            var roles = query.Roles.ToList();

            usersQuery = usersQuery.Where(user => context.AspNetUserRoles
                .Where(ur => ur.UserId == user.Id)
                .Join(context.AspNetRoles,
                      ur => ur.RoleId,
                      r => r.Id,
                      (ur, r) => r.Name)
                .Any(roleName => roleName != null && roles.Contains(roleName))
            );
        }

        usersQuery = usersQuery.OrderByDescending(u => u.CreatedAt);

        var pagedUsers = await usersQuery.PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);

        var userResponses = new List<UserResponse>();

        foreach (var user in pagedUsers.Items)
        {
            var roles = await userManager.GetRolesAsync(user);
            var role = roles.FirstOrDefault(r => !string.Equals(r, Roles.User, StringComparison.OrdinalIgnoreCase))
                       ?? Roles.User;

            var firstName = TranslationHelper.GetLocalizedValue(user.Person?.PersonTranslations, langCode, t => t.Firstname);
            var middleName = TranslationHelper.GetLocalizedValue(user.Person?.PersonTranslations, langCode, t => t.Lastname);
            var lastName = TranslationHelper.GetLocalizedValue(user.Person?.PersonTranslations, langCode, t => t.Middlename);

            var fullName = string.Join(" ", new[] { firstName, middleName, lastName }.Where(s => !string.IsNullOrEmpty(s)));

            userResponses.Add(new UserResponse
            {
                Id = user.Id,
                FullName = fullName,
                Email = user.Email,
                PhoneNumber = user.PhoneNumber,
                Role = role
            });
        }

        return new PaginatedList<UserResponse>(userResponses, pagedUsers.TotalCount, query.PageNumber, query.PageSize);
    }

    public async Task DisableUserAsync(string userId, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
            throw new RestApiResponseException("User not found.");

        if (user.DisableDate is not null || user.Id == currentUserService.Id)
            throw new RestApiResponseException("User is already disabled or you're trying to disable yourself.");

        if (await userManager.IsInRoleAsync(user, Roles.SuperAdmin))
            throw new RestApiResponseException("Cannot disable SuperAdmin.");

        user.DisableDate = DateTime.UtcNow;
        await LockoutUserAsync(user);
        await RevokeUserTokensAsync(user.Id, cancellationToken);

        await userManager.UpdateSecurityStampAsync(user);
    }

    public async Task RestoreUserAsync(string userId, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
            throw new RestApiResponseException("User not found.");

        if (user.DisableDate is null)
            throw new RestApiResponseException("User is not disabled.");

        user.DisableDate = null;

        await userManager.SetLockoutEndDateAsync(user, null);
        await userManager.ResetAccessFailedCountAsync(user);
        await userManager.UpdateSecurityStampAsync(user);
    }

    public async Task ApproveUserAsync(string userId, CancellationToken cancellationToken)
    {
        var user = await userManager.Users
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user == null)
            throw new RestApiResponseException("User not found.");

        user.RegistrationStatus = RegistrationStatus.Approved;

        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task RejectUserAsync(string userId, CancellationToken cancellationToken)
    {
        var user = await userManager.Users
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user == null)
            throw new RestApiResponseException("User not found.");

        user.RegistrationStatus = RegistrationStatus.Rejected;

        await context.SaveChangesAsync(cancellationToken);
    }

    private async Task LockoutUserAsync(User user)
    {
        await userManager.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddYears(100));
        await userManager.ResetAccessFailedCountAsync(user);
    }

    private async Task RevokeUserTokensAsync(string userId, CancellationToken cancellationToken)
    {
        var tokens = await tokenManager.FindBySubjectAsync(userId, cancellationToken).ToListAsync();
        foreach (var token in tokens)
        {
            await tokenManager.TryRevokeAsync(token, cancellationToken);
        }
    }
}
