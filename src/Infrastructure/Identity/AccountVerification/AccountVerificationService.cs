using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application._Settings;
using ArtsakhApp.Application._Settings.Models;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.Identity.AccountVerification;
using ArtsakhApp.Application.Identity.AccountVerification.Models.Commands;
using ArtsakhApp.Application.SmsSender;
using ArtsakhApp.Application.TempUsers;
using ArtsakhApp.Application.TimeProvider;
using ArtsakhApp.Application.VerificationCodes;
using ArtsakhApp.Application.VerificationCodes.Models.Commands;
using ArtsakhApp.Application.VerificationCodes.Models.Responses;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Serilog;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace ArtsakhApp.Infrastructure.Identity.AccountVerification;

public class AccountVerificationService : IAccountVerificationService
{
    private readonly UserManager<User> _userManager;
    private readonly IVerificationCodeService _verificationCodeService;
    private readonly ITempUserService _tempUserService;
    private readonly ICurrentUserService _currentUserService;
    private readonly ISmsSenderService _smsSenderService;
    private readonly IDateTime _dateTime;
    private readonly VerificationCodeSetting _verificationCodeSetting;

    public AccountVerificationService(
        UserManager<User> userManager,
        IVerificationCodeService verificationCodeService,
        ITempUserService tempUserService,
        ICurrentUserService currentUserService,
        ISmsSenderService smsSenderService,
        IDateTime dateTime,
        IApplicationSettings settings)
    {
        _userManager = userManager;
        _verificationCodeService = verificationCodeService;
        _tempUserService = tempUserService;
        _currentUserService = currentUserService;
        _smsSenderService = smsSenderService;
        _dateTime = dateTime;
        _verificationCodeSetting = settings.VerificationCodeSetting;
    }

    public async Task<Result<SmsResponse>> SendVerificationCodeAsync(string userId, string subscriberId, VerificationCodeType codeType, CancellationToken cancellationToken)
    {
        var contactType = codeType.GetContactType();

        var user = await _tempUserService.GetByIdAsync(userId, contactType, cancellationToken);

        if (IsContactAlreadyConfirmed(user, codeType))
            throw new RestApiResponseException(GetAlreadyConfirmedMessage(codeType));

        if (user.CodeLockoutEndTime > DateTime.UtcNow)
        {
            return AppErrors.VerificationErrors.CreateUserLockedError(user.CodeLockoutEndTime.Value - DateTime.UtcNow);
        }

        return await _verificationCodeService.SendAsync(user, subscriberId, null, contactType, codeType, cancellationToken);
    }

    public async Task<Result> CheckVerificationCodeAsync(CheckVerificationCodeCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.UserId))
            return AppErrors.UserErrors.UserIdRequired;

        var user = await _userManager.FindByIdAsync(request.UserId)
         ?? throw new NotFoundException(nameof(User));

        var checkResult = await _verificationCodeService.CheckAsync(request, cancellationToken);

        if (checkResult.Failed)
        {
            return Result.Failure(checkResult.Error!);
        }

        switch (request.ContactType)
        {
            case ContactType.Phone:
                user.PhoneNumberConfirmed = true;
                break;

            case ContactType.Email:
                user.EmailConfirmed = true;
                break;

            default:
                throw new RestApiResponseException(ErrorMessage.InvalidContactType);
        }

        await _userManager.UpdateAsync(user);
        return Result.Success();
    }

    public async Task<SmsResponse> SendOneTimeCodeAsync(CancellationToken cancellationToken = default)
    {
        var userId = _currentUserService.Id;
        if (string.IsNullOrWhiteSpace(userId))
            throw new RestApiResponseException("User is not authenticated.");

        var user = await _userManager.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user == null || string.IsNullOrWhiteSpace(user.PhoneNumber))
            throw new RestApiResponseException("User or phone number not found.");

        if (user.TwoFactorAttemptsCount >= _verificationCodeSetting.TwoFactorAttemptsMaxCnt)
        {
            throw new RestApiResponseException(ErrorMessage.ExceededMessageAttempts);
        }

        await _userManager.UpdateSecurityStampAsync(user);

        var token = await _userManager.GenerateTwoFactorTokenAsync(user, TokenOptions.DefaultPhoneProvider);

        var smsMessage = SmsMessageTemplate.Get(user.PreferredLanguage, token);
        var result = await _smsSenderService.SendMessage(user.PhoneNumber, smsMessage);

        if (!result.Success)
        {
            Log.Logger.Warning("Failed to send phone verification code to {PhoneNumber}. Error: {ErrorMessage}. [Testing Mode: Continuing anyway]", user.PhoneNumber, ErrorMessage.CannotSendCode);
        }

        user.TwoFactorAttemptsCount++;
        user.TwoFactorVerifyFailedAttempts = 0;
        await _userManager.UpdateAsync(user);

        var resendTime = _dateTime.Now.AddMinutes(2);

        return new SmsResponse
        {
            Success = true,
            Code = token,
            ResendTime = resendTime
        };
    }

    public async Task<Result<bool>> VerifyOneTimeCodeAsync(VerifyCodeCommand request, CancellationToken cancellationToken = default)
    {
        var userId = _currentUserService.Id;
        if (string.IsNullOrWhiteSpace(userId))
            throw new NotFoundException(nameof(User));

        var user = await _userManager.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new NotFoundException(nameof(User));

        if (user.TwoFactorVerifyFailedAttempts >= _verificationCodeSetting.IdentityVerifyMaxAttempts)
            return AppErrors.VerificationErrors.CodeCheckMaxCountExceeded;

        var isValid = await _userManager.VerifyTwoFactorTokenAsync(user, TokenOptions.DefaultPhoneProvider, request.Code);
        if (!isValid)
        {
            user.TwoFactorVerifyFailedAttempts++;
            await _userManager.UpdateAsync(user);
            return AppErrors.VerificationErrors.InvalidCode;
        }

        user.TwoFactorAttemptsCount = 0;
        user.TwoFactorVerifyFailedAttempts = 0;
        await _userManager.UpdateAsync(user);

        return Result<bool>.Success(true);
    }

    private static bool IsContactAlreadyConfirmed(User tempUser, VerificationCodeType codeType) => codeType switch
    {
        VerificationCodeType.RegistrationPhoneNumberVerify => tempUser.PhoneNumberConfirmed,
        VerificationCodeType.EmailVerification => tempUser.EmailConfirmed,
        _ => false
    };

    private static string GetAlreadyConfirmedMessage(VerificationCodeType codeType) => codeType switch
    {
        VerificationCodeType.RegistrationPhoneNumberVerify => ErrorMessage.PhoneNumberAlreadyConfirmed,
        VerificationCodeType.EmailVerification => ErrorMessage.EmailAlreadyConfirmed,
        _ => "Contact already confirmed."
    };
}
