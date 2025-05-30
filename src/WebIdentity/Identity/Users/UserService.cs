using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.WebIdentity.Identity.Users.Responses;
using ArtsakhApp.WebIdentity.Identity.Users.Models;
using Microsoft.AspNetCore.Identity;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.Common.Mappings;
using Microsoft.EntityFrameworkCore;
using Polly;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Domain.Constants;
using OpenIddict.Abstractions;
using ArtsakhApp.WebIdentity._Common.Helpers;

namespace ArtsakhApp.WebIdentity.Identity.Users;

public class UserService(
    UserManager<User> userManager,
    IApplicationDbContext context,
    ICurrentUserService currentUserService,
    IOpenIddictTokenManager tokenManager) : IUserService
{
    public async Task<PaginatedList<UserResponse>> GetUsersByDisabledStatusAsync(GetUsersByDisabledStatusQuery query, CancellationToken cancellationToken)
    {
        var langCode = LanguageHelper.ToCode(query.Language);

        var usersQuery = userManager.Users
            .Where(u => query.IsDisabled ? u.DisableDate != null : u.DisableDate == null)
            .OrderByDescending(u => u.CreatedAt)
            .Include(u => u.Person);

        var pagedUsers = await usersQuery.PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);

        var userResponses = new List<UserResponse>();

        foreach (var user in pagedUsers.Items)
        {
            var role = (await userManager.GetRolesAsync(user)).FirstOrDefault() ?? string.Empty;

            userResponses.Add(new UserResponse
            {
                Id = user.Id,
                Firstname = TranslationHelper.GetLocalizedValue(user.Person?.Firstname, langCode),
                Lastname = TranslationHelper.GetLocalizedValue(user.Person?.Lastname, langCode),
                Middlename = TranslationHelper.GetLocalizedValue(user.Person?.Middlename, langCode),
                Email = user.Email,
                PhoneNumber = user.PhoneNumber,
                UserName = user.UserName,
                Role = role
            });
        }

        return new PaginatedList<UserResponse>(userResponses, pagedUsers.TotalCount, query.PageNumber, query.PageSize);
    }

    public async Task<List<EmployeePermissionResponse>> GetPermissionsByEmployeeIdAsync(string userId, CancellationToken cancellationToken)
    {
        return await context.EmployeePermissions
            .Where(p => p.UserId == userId)
            .Select(p => new EmployeePermissionResponse
            {
                InformationType = p.InformationType,
                ActionType = p.ActionType
            })
            .ToListAsync(cancellationToken);
    }

    public async Task DisableUserAsync(string userId, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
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
