using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.WebIdentity._Common.Helpers;
using ArtsakhApp.WebIdentity.Employees.EmployeePermissions;
using ArtsakhApp.WebIdentity.Employees.EmployeePermissions.Models.Queries;
using ArtsakhApp.WebIdentity.Employees.EmployeePermissions.Models.Responses;
using ArtsakhApp.WebIdentity.Employees.Models.Commands;
using ArtsakhApp.WebIdentity.Employees.Models.Responses;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ArtsakhApp.WebIdentity.Employees;

public class EmployeeService(
    UserManager<User> userManager,
    IApplicationDbContext context,
    IEmployeePermissionService employeePermissionService) : IEmployeeService
{
    public async Task UpdateEmployeeAsync(UpdateEmployeeCommand request, CancellationToken cancellationToken)
    {
        await context.BeginTransactionAsync();

        var user = await userManager.Users
            .Include(u => u.EmployeeProfile)
            .FirstOrDefaultAsync(u => u.Id == request.UserId, cancellationToken) 
            ?? throw new NotFoundException(nameof(User));

        if (user.EmployeeProfile is null)
            throw new RestApiResponseException("Employee profile not found.");

        user.PreferredLanguage = request.PreferredLanguage;

        user.EmployeeProfile.FirstName = request.FirstName;
        user.EmployeeProfile.LastName = request.LastName;
        user.EmployeeProfile.MiddleName = request.MiddleName;

        var newUserName = $"{request.CountryCode}{request.PhoneNumber}";

        if (!string.IsNullOrWhiteSpace(newUserName) && user.UserName != newUserName)
        {
            user.CountryCode = request.CountryCode;
            user.PhoneNumber = request.PhoneNumber;
            user.PhoneNumberConfirmed = false;
            user.UserName = newUserName;
            user.SmsVerificationAttempts = 0;
        }

        if (!string.IsNullOrWhiteSpace(request.Email) && request.Email != user.Email)
        {
            user.Email = request.Email;
            user.EmailConfirmed = false;
            user.EmailVerificationAttempts = 0;
        }

        var currentRoles = await userManager.GetRolesAsync(user);
        var currentRole = currentRoles.FirstOrDefault();

        if (!string.Equals(currentRole, request.Role, StringComparison.OrdinalIgnoreCase))
        {
            if (!string.IsNullOrEmpty(currentRole))
            {
                await userManager.RemoveFromRoleAsync(user, currentRole);
            }

            var roleResult = await userManager.AddToRoleAsync(user, request.Role);
            if (!roleResult.Succeeded)
            {
                var errors = string.Join(", ", roleResult.Errors.Select(e => e.Description));
                throw new RestApiResponseException(errors);
            }
        }

        if (request.Role == Roles.Secretary && request.Permissions?.Count > 0)
        {
            throw new RestApiResponseException("Secretary role is not allowed to have any permissions.");
        }

        var existingPermissions = await context.EmployeePermissions
            .Where(p => p.EmployeeProfileId == user.EmployeeProfile.Id)
            .ToListAsync(cancellationToken);

        context.EmployeePermissions.RemoveRange(existingPermissions);

        if (request.Permissions?.Count > 0)
        {
            employeePermissionService.ValidatePermissions(request.Permissions);
            var newPermissions = employeePermissionService.CreatePermissions(request.Permissions, user.EmployeeProfile.Id);
            context.EmployeePermissions.AddRange(newPermissions);
        }

        await context.CommitTransactionAsync();
    }

    public async Task<List<EmployeePermissionResponse>> GetPermissionsByEmployeeIdAsync(string userId, CancellationToken cancellationToken)
    {
       return await context.EmployeeProfiles
            .Where(ep => ep.UserId == userId)
            .SelectMany(ep => ep.Permissions) 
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
            .Include(u => u.EmployeeProfile)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new NotFoundException(nameof(User), userId);

        var role = (await userManager.GetRolesAsync(user))
            .FirstOrDefault();

        var permissions = await context.EmployeeProfiles
            .Where(ep => ep.UserId == userId)
            .SelectMany(ep => ep.Permissions)
            .GroupBy(p => p.InformationType)
            .Select(g => new EmployeePermissionResponse
            {
                InformationType = g.Key,
                ActionTypes = g.Select(p => p.ActionType).Distinct().ToList()
            })
            .ToListAsync(cancellationToken);

        return new EmployeeResponse
        {
            Id = user.Id,
            Email = user.Email,
            CountryCode = user.CountryCode,
            PhoneNumber = user.PhoneNumber,
            Role = role,
            PreferredLanguage = user.PreferredLanguage,
            FirstName = user.EmployeeProfile?.FirstName,
            LastName = user.EmployeeProfile?.LastName,
            MiddleName = user.EmployeeProfile?.MiddleName,
            Permissions = permissions
        };
    }

    public async Task<PaginatedList<UserResponse>> GetEmployeesByDisabledStatusAsync(GetEmployeesByDisabledStatusQuery query, CancellationToken cancellationToken)
    {
        var langCode = query.Language.ToCode();

        var usersQuery = from user in userManager.Users
                         join ep in context.EmployeeProfiles on user.Id equals ep.UserId into epGroup
                         from employeeProfile in epGroup.DefaultIfEmpty()
                         where query.IsDisabled ? user.DisableDate != null : user.DisableDate == null
                         where employeeProfile != null
                         select user;

        usersQuery = usersQuery
            .AsNoTracking()
            .Include(u => u.EmployeeProfile);

        if (!string.IsNullOrWhiteSpace(query.FirstName))
        {
            usersQuery = usersQuery.Where(u =>
                u.EmployeeProfile != null && u.EmployeeProfile.FirstName.Trim().ToLower().Contains(query.FirstName.Trim().ToLower()));
        }

        if (!string.IsNullOrWhiteSpace(query.LastName))
        {
            usersQuery = usersQuery.Where(u =>
               u.EmployeeProfile != null && u.EmployeeProfile.LastName.Trim().ToLower().Contains(query.LastName.Trim().ToLower()));
        }

        if (!string.IsNullOrWhiteSpace(query.MiddleName))
        {
            usersQuery = usersQuery.Where(u =>
                u.Person != null &&
                u.Person.PersonTranslations.Any(t =>
                    t.MiddleName.Trim().ToLower().Contains(query.MiddleName.Trim().ToLower())));
        }

        if (!string.IsNullOrWhiteSpace(query.PhoneNumber))
        {
            usersQuery = usersQuery.Where(u => u.UserName!.Contains(query.PhoneNumber));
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
            var role = roles.FirstOrDefault();

            userResponses.Add(new UserResponse
            {
                Id = user.Id,
                FullName = string.Join(" ", new[]
                {
                    user.EmployeeProfile?.FirstName,
                    user.EmployeeProfile?.MiddleName,
                    user.EmployeeProfile?.LastName
                }.Where(s => !string.IsNullOrWhiteSpace(s))),
                Email = user.Email,
                PhoneNumber = user.UserName,
                Role = role ?? string.Empty,
                DisableDate = user.DisableDate,
                DisableReason = user.DisableReason,
                PreferredLanguage = user.PreferredLanguage
            });
        }

        return new PaginatedList<UserResponse>(userResponses, pagedUsers.TotalCount, query.PageNumber, query.PageSize);
    }
}
