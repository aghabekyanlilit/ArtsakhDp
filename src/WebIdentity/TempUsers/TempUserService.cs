using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Settings;
using ArtsakhApp.Application._Settings.Models;
using ArtsakhApp.Application.Common.Exceptions;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ArtsakhApp.Application.TempUsers;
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

        var hasExceededAttempts = contactType switch
        {
            ContactType.Phone => tempUser.SmsVerificationAttempts >= _verificationCodeSetting.SmsAttemptsMaxCnt,
            ContactType.Email => tempUser.EmailVerificationAttempts >= _verificationCodeSetting.EmailAttemptsMaxCnt,
            _ => throw new RestApiResponseException("Invalid contact type.")
        };

        if (hasExceededAttempts)
        {
            throw new RestApiResponseException(
                "Օգտատերը սպառել է հաղորդագրություն ստանալու հնարավորությունը։ Մանրամասն տեղեկությունների համար դիմել բանկ։");
        }

        return tempUser;
    }
}
