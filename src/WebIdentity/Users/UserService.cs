using ArtsakhApp.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Application.People;
using ArtsakhApp.Domain.Enums;
using ArtsakhApp.Application.FileMetadataEntries.Models.Commands;
using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.WebIdentity.Users.Models.Commands;
using ArtsakhApp.Application._Settings;
using ArtsakhApp.Application._Settings.Models;
using ArtsakhApp.Application.TimeProvider;
using ArtsakhApp.Application.People.Models.Commands.Shared;
using ArtsakhApp.Domain.Constants;
using OpenIddict.Abstractions;
using ArtsakhApp.WebIdentity._Common.Helpers;
using ArtsakhApp.Application._Common.Constants;

namespace ArtsakhApp.WebIdentity.Users;

public class UserService : IUserService
{
    private readonly UserManager<User> _userManager;
    private readonly ICurrentUserService _currentUserService;
    private readonly IPersonService _personService;
    private readonly VerificationCodeSetting _verificationCodeSetting;
    private readonly IDateTime _dateTime;
    private readonly IOpenIddictTokenManager _tokenManager;
    public UserService(
        UserManager<User> userManager,
        ICurrentUserService currentUserService,
        IPersonService personService,
        IApplicationSettings settings,
        IDateTime dateTime,
        IOpenIddictTokenManager tokenManager)
    {
        _userManager = userManager;
        _currentUserService = currentUserService;
        _personService = personService;
        _verificationCodeSetting = settings.VerificationCodeSetting;
        _dateTime = dateTime;
        _tokenManager = tokenManager;
    }

    public async Task CompleteUserProfileAsync(
       PersonExtendedCommand request,
       List<CreateFileMetadataCommand> createFileRequests,
       CancellationToken cancellationToken)
    {
        var user = await _userManager.Users
            .FirstOrDefaultAsync(u => u.Id == _currentUserService.Id, cancellationToken) ?? throw new NotFoundException(nameof(User));

        if (user.PersonId == null)
            throw new RestApiResponseException("User does not have a person profile associated.");

        await _personService.CompletePersonProfileAsync(
            user.PersonId.Value, request, createFileRequests, cancellationToken);

        user.RegistrationStatus = RegistrationStatus.Completed;
            await _userManager.UpdateAsync(user);        
    }

    public async Task ChangePhoneNumberAsync(ChangePhoneNumberCommand request, CancellationToken cancellationToken)
    {
        var user = await _userManager.Users
            .FirstOrDefaultAsync(u => u.Id == _currentUserService.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(User), _currentUserService.Id!);

        var phoneNumber = $"{request.CountryCode.Trim()}{request.NewPhoneNumber.Trim()}";

        if (user.PendingPhoneNumber != phoneNumber)
            throw new RestApiResponseException("Phone number not verified.");

        EnsureContactChangeLimit(user, ContactType.Phone);

        user.CountryCode = request.CountryCode;
        user.PhoneNumber = request.NewPhoneNumber;
        user.UserName = $"{request.CountryCode}{request.NewPhoneNumber.Replace(" ", "")}";

        await _userManager.UpdateAsync(user);
    }

    public async Task ChangeEmailAsync(ChangeEmailCommand request, CancellationToken cancellationToken)
    {
        var user = await _userManager.Users
            .FirstOrDefaultAsync(u => u.Id == _currentUserService.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(User), _currentUserService.Id!);

        if (user.PendingEmail != request.NewEmail)
            throw new RestApiResponseException("Email not verified.");

        EnsureContactChangeLimit(user, ContactType.Email);

        user.Email = request.NewEmail;

        await _userManager.UpdateAsync(user);
    }

    private void EnsureContactChangeLimit(User user, ContactType type)
    {
        var now = _dateTime.Now;
        var today = now.Date;

        if (type == ContactType.Phone)
        {
            if (user.LastPhoneChangeDate?.Date == today)
            {
                if (user.DailyPhoneChangeAttempts >= _verificationCodeSetting.MaxDailyPhoneChanges)
                    throw new RestApiResponseException(ErrorMessage.ExceededDailyPhoneChanges);

                user.DailyPhoneChangeAttempts++;
            }
            else
            {
                user.LastPhoneChangeDate = now;
                user.DailyPhoneChangeAttempts = 1;
            }
        }
        else if (type == ContactType.Email)
        {
            if (user.LastEmailChangeDate?.Date == today)
            {
                if (user.DailyEmailChangeAttempts >= _verificationCodeSetting.MaxDailyEmailChanges)
                    throw new RestApiResponseException(ErrorMessage.ExceededDailyEmailChanges);

                user.DailyEmailChangeAttempts++;
            }
            else
            {
                user.LastEmailChangeDate = now;
                user.DailyEmailChangeAttempts = 1;
            }
        }
    }

    public async Task DisableUserAsync(DisableUserCommand request, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(request.UserId);
        if (user is null)
            throw new RestApiResponseException("User not found.");

        if (user.DisableDate is not null || user.Id == _currentUserService.Id)
            throw new RestApiResponseException("User is already disabled or you're trying to disable yourself.");

        if (await _userManager.IsInRoleAsync(user, Roles.SuperAdmin))
            throw new RestApiResponseException("Cannot disable SuperAdmin.");

        user.DisableDate = DateTime.UtcNow;
        user.DisableReason = request.Reason;

        await LockoutUserAsync(user);
        await RevokeUserTokensAsync(user.Id, cancellationToken);

        await _userManager.UpdateAsync(user);
        await _userManager.UpdateSecurityStampAsync(user);
    }

    public async Task RestoreUserAsync(string userId, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
            throw new RestApiResponseException("User not found.");

        if (user.DisableDate is null)
            throw new RestApiResponseException("User is not disabled.");

        user.DisableDate = null;
        user.DisableReason = null;

        await _userManager.SetLockoutEndDateAsync(user, null);
        await _userManager.ResetAccessFailedCountAsync(user);
        await _userManager.UpdateAsync(user);
        await _userManager.UpdateSecurityStampAsync(user);
    }

    private async Task LockoutUserAsync(User user)
    {
        await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddYears(100));
        await _userManager.ResetAccessFailedCountAsync(user);
    }

    private async Task RevokeUserTokensAsync(string userId, CancellationToken cancellationToken)
    {
        var tokens = await _tokenManager.FindBySubjectAsync(userId, cancellationToken).ToListAsync();
        foreach (var token in tokens)
        {
            await _tokenManager.TryRevokeAsync(token, cancellationToken);
        }
    }
}
