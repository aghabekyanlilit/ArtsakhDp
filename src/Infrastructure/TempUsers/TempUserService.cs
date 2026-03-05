using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Settings;
using ArtsakhApp.Application._Settings.Models;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;
using ArtsakhApp.Application.TempUsers.Models.Responses;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

using ArtsakhApp.Application.TempUsers;

namespace ArtsakhApp.Infrastructure.TempUsers;
public class TempUserService : ITempUserService
{
    private readonly UserManager<User> _userManager;
    private readonly VerificationCodeSetting _verificationCodeSetting;

    public TempUserService(UserManager<User> userManager, IApplicationSettings settings)
    {
        _userManager = userManager;
        _verificationCodeSetting = settings.VerificationCodeSetting;
    }

    public async Task<User> GetByIdAsync(string tempUserId, ContactType contactType, CancellationToken cancellationToken)
    {
        var tempUser = await _userManager.Users.SingleOrDefaultAsync(x => x.Id == tempUserId, cancellationToken);

        if (tempUser == null)
        {
            throw new NotFoundException(nameof(User), tempUserId);
        }

        if (tempUser.MessageAttemptsLockoutEnd.HasValue && tempUser.MessageAttemptsLockoutEnd.Value <= DateTime.Now)
        {
            tempUser.MessageAttemptsLockoutEnd = null;
            tempUser.SmsVerificationAttempts = 0;
            tempUser.EmailVerificationAttempts = 0;
            await _userManager.UpdateAsync(tempUser);
        }

        var hasExceededAttempts = contactType switch
        {
            ContactType.Phone => tempUser.SmsVerificationAttempts >= _verificationCodeSetting.SmsAttemptsMaxCnt,
            ContactType.Email => tempUser.EmailVerificationAttempts >= _verificationCodeSetting.EmailAttemptsMaxCnt,
            _ => throw new RestApiResponseException(ErrorMessage.InvalidContactType)
        };

        if (hasExceededAttempts)
        {
            throw new RestApiResponseException(ErrorMessage.ExceededMessageAttempts);
        }

        return tempUser;
    }

    public async Task<TempUserResponse> GetTempUserDataAsync(string tempUserId, CancellationToken cancellationToken)
    {
        var user = await _userManager.Users.SingleOrDefaultAsync(x => x.Id == tempUserId, cancellationToken) 
            ?? throw new NotFoundException(nameof(User), tempUserId);

        return new TempUserResponse
        {
            Id = user.Id,
            EmailConfirmed = user.EmailConfirmed,
            Email = user.Email!,
            PhoneNumberConfirmed = user.PhoneNumberConfirmed,
            FullPhoneNumber = $"{user.CountryCode} {user.PhoneNumber}"
        };
    }
}
