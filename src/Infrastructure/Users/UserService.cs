using ArtsakhApp.Application.Users;
﻿using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Application._Settings;
using ArtsakhApp.Application._Settings.Models;
using ArtsakhApp.Application.ActionHistories;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.TimeProvider;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;
using ArtsakhApp.Application.Users.Models.Commands;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ArtsakhApp.Infrastructure.Users;

public class UserService : IUserService
{
    private readonly UserManager<User> _userManager;
    private readonly ICurrentUserService _currentUserService;
    private readonly VerificationCodeSetting _verificationCodeSetting;
    private readonly IDateTime _dateTime;
    private readonly IActionHistoryService _actionHistoryService;
    private readonly IUserTokenService _userTokenService;

    public UserService(
        UserManager<User> userManager,
        ICurrentUserService currentUserService,
        IApplicationSettings settings,
        IDateTime dateTime,
        IActionHistoryService actionHistoryService,
        IUserTokenService userTokenService)
    {
        _userManager = userManager;
        _currentUserService = currentUserService;
        _verificationCodeSetting = settings.VerificationCodeSetting;
        _dateTime = dateTime;
        _actionHistoryService = actionHistoryService;
        _userTokenService = userTokenService;
    }

    public async Task ChangePhoneNumberAsync(ChangePhoneNumberCommand request, CancellationToken cancellationToken)
    {
        var user = await _userManager.Users
            .FirstOrDefaultAsync(u => u.Id == _currentUserService.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(User), _currentUserService.Id!);

        var newPhoneNumber = request.NewPhoneNumber.Trim().Replace(" ", "");
        var countryCode = request.CountryCode.Trim();
        var phoneNumber = $"{countryCode}{newPhoneNumber}";

        if (user.PendingPhoneNumber != phoneNumber)
            throw new RestApiResponseException("Phone number not verified.");

        if (await _userManager.Users.AnyAsync(u => u.Id != user.Id && u.PhoneNumber == newPhoneNumber && u.CountryCode == countryCode, cancellationToken))
            throw new RestApiResponseException("The requested phone number is already in use.");

        EnsureContactChangeLimit(user, ContactType.Phone);

        user.CountryCode = countryCode;
        user.PhoneNumber = newPhoneNumber;
        user.UserName = phoneNumber;

        await _userTokenService.RevokeUserTokensAsync(user.Id, cancellationToken);
        await _userManager.UpdateSecurityStampAsync(user);

        await _actionHistoryService.CreateAsync(
             entityId: Guid.Parse(user.Id),
             entityType: EntityType.User,
             eventType: HistoryEventType.PhoneChanged,
             targetDisplayName: phoneNumber,
             comment: "Customer changed phone number",
             cancellationToken: cancellationToken
        );
    }

    public async Task ChangeEmailAsync(ChangeEmailCommand request, CancellationToken cancellationToken)
    {
        var user = await _userManager.Users
            .FirstOrDefaultAsync(u => u.Id == _currentUserService.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(User), _currentUserService.Id!);

        var newEmail = request.NewEmail.Trim().ToLower();

        if (user.PendingEmail?.ToLower() != newEmail)
            throw new RestApiResponseException("Email not verified.");

        if (await _userManager.Users.AnyAsync(u => u.Id != user.Id && u.Email!.ToLower() == newEmail, cancellationToken))
            throw new RestApiResponseException("The requested email address is already in use.");

        EnsureContactChangeLimit(user, ContactType.Email);

        user.Email = newEmail;

        await _actionHistoryService.CreateAsync(
            entityId: Guid.Parse(user.Id),
            entityType: EntityType.User,
            eventType: HistoryEventType.EmailChanged,
            targetDisplayName: request.NewEmail,
            comment: "Customer changed email",
            cancellationToken: cancellationToken
        );

        await _userTokenService.RevokeUserTokensAsync(user.Id, cancellationToken);
        await _userManager.UpdateSecurityStampAsync(user);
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
        user.IsSignalROnline = false;

        await LockoutUserAsync(user);
        await _userTokenService.RevokeUserTokensAsync(user.Id, cancellationToken);

        await _userManager.UpdateAsync(user);
        await _userManager.UpdateSecurityStampAsync(user);

        await _actionHistoryService.CreateAsync(
            entityId: Guid.Parse(user.Id),
            entityType: EntityType.User,
            eventType: HistoryEventType.Deactivated, 
            targetDisplayName: user.UserName,
            comment: "User account deactivated",
            cancellationToken: cancellationToken
        );
    }

    public async Task RestoreUserAsync(string userId, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
            throw new RestApiResponseException("User not found.");

        var lockoutEnd = await _userManager.GetLockoutEndDateAsync(user);
        var isLockedOut = lockoutEnd.HasValue && lockoutEnd.Value > DateTimeOffset.UtcNow;

        if (user.DisableDate is null && !isLockedOut)
        {
            var status = user.DisableDate is null ? "active" : "disabled";
            throw new RestApiResponseException($"User is {status} and not locked out.");
        }

        user.DisableDate = null;
        user.DisableReason = null;
        user.SmsVerificationAttempts = 0;
        user.EmailVerificationAttempts = 0;
        user.TwoFactorAttemptsCount = 0;
        user.MessageAttemptsLockoutEnd = null;
        user.IsSignalROnline = false;

        await _userManager.SetLockoutEndDateAsync(user, null);
        await _userManager.ResetAccessFailedCountAsync(user);
        await _userManager.UpdateAsync(user);
        await _userManager.UpdateSecurityStampAsync(user);

        await _actionHistoryService.CreateAsync(
           entityId: Guid.Parse(user.Id),
           entityType: EntityType.User,
           eventType: HistoryEventType.Reactivated,
           targetDisplayName: user.UserName,
           comment: "User account reactivated",
           cancellationToken: cancellationToken
       );
    }

    public async Task ResetVerificationAttemptsAsync(string userId, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
            throw new RestApiResponseException("User not found.");

        user.SmsVerificationAttempts = 0;
        user.EmailVerificationAttempts = 0;
        user.TwoFactorAttemptsCount = 0;
        user.MessageAttemptsLockoutEnd = null;

        await _userManager.UpdateAsync(user);

        await _actionHistoryService.CreateAsync(
           entityId: Guid.Parse(user.Id),
           entityType: EntityType.User,
           eventType: HistoryEventType.Updated,
           targetDisplayName: user.UserName,
           comment: "Admin reset verification attempts",
           cancellationToken: cancellationToken
       );
    }

    private async Task LockoutUserAsync(User user)
    {
        await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddYears(100));
        await _userManager.ResetAccessFailedCountAsync(user);
    }
}
