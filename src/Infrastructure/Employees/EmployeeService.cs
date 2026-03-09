using ArtsakhApp.Application.Employees;
﻿using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.ActionHistories;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;
using ArtsakhApp.Application.Employees.EmployeePermissions.Models.Queries;
using ArtsakhApp.Application.Employees.EmployeePermissions.Models.Responses;
using ArtsakhApp.Application.Employees.Models.Commands;
using ArtsakhApp.Application.Employees.Models.Responses;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ArtsakhApp.Infrastructure.Employees;

public class EmployeeService(
    UserManager<User> userManager,
    IApplicationDbContext context,
    IActionHistoryService actionHistoryService,
    IUserTokenService userTokenService) : IEmployeeService
{
    public async Task UpdateEmployeeAsync(UpdateEmployeeCommand request, CancellationToken cancellationToken)
    {
        await context.BeginTransactionAsync();
        var user = await userManager.Users
                    .Include(u => u.EmployeeProfile)
                    .FirstOrDefaultAsync(u => u.Id == request.UserId, cancellationToken)
                    ?? throw new NotFoundException(nameof(User));

        var employeeProfile = user.EmployeeProfile ??
            throw new RestApiResponseException("Employee profile not found.");

        if (user.DisableDate != null)
            throw new RestApiResponseException("Cannot edit data of a deactivated employee.");

        bool sensitiveDataChanged = false;

        user.PreferredLanguage = request.Name.Language;
        employeeProfile.FirstName = request.Name.FirstName;
        employeeProfile.LastName = request.Name.LastName;
        employeeProfile.MiddleName = request.Name.MiddleName;

        var newUserName = $"{request.CountryCode}{request.PhoneNumber}";
        if (!string.Equals(user.UserName, newUserName, StringComparison.OrdinalIgnoreCase))
        {
            user.CountryCode = request.CountryCode;
            user.PhoneNumber = request.PhoneNumber;
            user.PhoneNumberConfirmed = false;
            user.UserName = newUserName;
            user.SmsVerificationAttempts = 0;
            sensitiveDataChanged = true;
        }

        if (!string.Equals(user.Email, request.Email, StringComparison.OrdinalIgnoreCase))
        {
            user.Email = request.Email;
            user.EmailConfirmed = false;
            user.EmailVerificationAttempts = 0;
            sensitiveDataChanged = true;
        }

        var currentRole = (await userManager.GetRolesAsync(user)).FirstOrDefault();
        if (!string.Equals(currentRole, request.Role, StringComparison.OrdinalIgnoreCase))
        {
            if (currentRole is not null)
                await userManager.RemoveFromRoleAsync(user, currentRole);

            var roleResult = await userManager.AddToRoleAsync(user, request.Role);
            if (!roleResult.Succeeded)
                throw new RestApiResponseException(string.Join(", ", roleResult.Errors.Select(e => e.Description)));

            sensitiveDataChanged = true;
        }

        var existingPermissions = await context.EmployeePermissions
            .Where(p => p.EmployeeProfileId == employeeProfile.Id)
            .Select(p => new { p.InformationType, p.ActionType })
            .ToListAsync(cancellationToken);

        var newPermissions = request.Permissions
            .SelectMany(p => p.ActionTypes.Select(a => new { p.InformationType, ActionType = a }))
            .ToList();

        var toAdd = newPermissions.Except(existingPermissions).ToList();
        var toRemove = existingPermissions.Except(newPermissions).ToList();

        if (toAdd.Any() || toRemove.Any())
        {
            var toRemoveLookup = toRemove
                .Select(r => new { r.InformationType, r.ActionType })
                .ToHashSet();

            var removeEntities = await context.EmployeePermissions
                .Where(p => p.EmployeeProfileId == employeeProfile.Id)
                .ToListAsync(cancellationToken);

            var toRemoveEntities = removeEntities
                .Where(p => toRemoveLookup.Contains(new { p.InformationType, p.ActionType }))
                .ToList();

            if (toRemoveEntities.Count > 0)
                context.EmployeePermissions.RemoveRange(toRemoveEntities);

            foreach (var permission in toAdd)
            {
                context.EmployeePermissions.Add(new EmployeePermission
                {
                    EmployeeProfileId = employeeProfile.Id,
                    InformationType = permission.InformationType,
                    ActionType = permission.ActionType
                });
            }

            sensitiveDataChanged = true;
        }

        await context.SaveChangesAsync(cancellationToken);
        await context.CommitTransactionAsync();

        if (sensitiveDataChanged)
        {
            await userTokenService.RevokeUserTokensAsync(user.Id, cancellationToken);
            await userManager.UpdateSecurityStampAsync(user);
        }

        await actionHistoryService.CreateAsync(
            entityId: Guid.Parse(user.Id),
            entityType: EntityType.User,
            eventType: HistoryEventType.Updated,
            targetDisplayName: user.UserName,
            cancellationToken: cancellationToken
        );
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

    public async Task<PaginatedList<UserResponse>> GetEmployeesByDisabledStatusAsync(
        GetEmployeesByDisabledStatusQuery query, 
        CancellationToken cancellationToken)
    {
        var langCode = query.Language.ToCode();

        var usersQuery = context.Users
            .AsNoTracking()
            .Include(u => u.EmployeeProfile)
            .Where(u => u.EmployeeProfile != null
                 && (query.IsDisabled ? u.DisableDate != null : u.DisableDate == null));

        if (!string.IsNullOrWhiteSpace(query.FirstName))
        {
            usersQuery = usersQuery.Where(u =>
               u.EmployeeProfile!.FirstName.Trim().ToLower().Contains(query.FirstName.Trim().ToLower()));
        }

        if (!string.IsNullOrWhiteSpace(query.LastName))
        {
            usersQuery = usersQuery.Where(u =>
               u.EmployeeProfile!.LastName.Trim().ToLower().Contains(query.LastName.Trim().ToLower()));
        }

        if (!string.IsNullOrWhiteSpace(query.MiddleName))
        {
            usersQuery = usersQuery.Where(u =>
                u.EmployeeProfile!.MiddleName.Trim().ToLower().Contains(query.MiddleName.Trim().ToLower()));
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
        var now = DateTime.UtcNow;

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
                DisableReason = user.DisableReason,
                IsDisabled = user.DisableDate != null,
                LockoutEnabled = user.LockoutEnd > now,
                MessageLockoutEnabled = user.MessageAttemptsLockoutEnd > now,
                PreferredLanguage = user.PreferredLanguage
            });
        }

        return new PaginatedList<UserResponse>(userResponses, pagedUsers.TotalCount, query.PageNumber, query.PageSize);
    }
}
