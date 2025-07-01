using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Application.SmsSender;
using ArtsakhApp.Application.TempUsers;
using ArtsakhApp.Application.TimeProvider;
using ArtsakhApp.Application.VerificationCodes;
using ArtsakhApp.Application.VerificationCodes.Models.Commands;
using ArtsakhApp.Application.VerificationCodes.Models.Responses;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;
using ArtsakhApp.WebIdentity.Identity.AccountVerification.Models.Commands;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ArtsakhApp.WebIdentity.Identity.AccountVerification;

public class AccountVerificationService : IAccountVerificationService
{
    private readonly UserManager<User> _userManager;
    private readonly IVerificationCodeService _verificationCodeService;
    private readonly ITempUserService _tempUserService;
    private readonly ICurrentUserService _currentUserService;
    private readonly ISmsSenderService _smsSenderService;
    private readonly IDateTime _dateTime;

    public AccountVerificationService(
        UserManager<User> userManager,
        IVerificationCodeService verificationCodeService,
        ITempUserService tempUserService,
        ICurrentUserService currentUserService,
        ISmsSenderService smsSenderService,
        IDateTime dateTime)
    {
        _userManager = userManager;
        _verificationCodeService = verificationCodeService;
        _tempUserService = tempUserService;
        _currentUserService = currentUserService;
        _smsSenderService = smsSenderService;
        _dateTime = dateTime;
    }

    public async Task<Result<SmsResponse>> SendVerificationCodeAsync(string userId, string subscriberId, VerificationCodeType codeType, CancellationToken cancellationToken)
    {
        var contactType = codeType.GetContactType();

        var user = await _tempUserService.GetByIdAsync(userId, contactType, cancellationToken);

        if (IsContactAlreadyConfirmed(user, codeType))
            throw new RestApiResponseException(GetAlreadyConfirmedMessage(codeType));

        if (user.CodeLockoutEndTime > DateTime.UtcNow)
        {
            var remaining = user.CodeLockoutEndTime.Value - DateTime.UtcNow;
            var minutes = remaining.Minutes;
            var seconds = remaining.Seconds;

            var message = minutes > 0
                ? $"{ErrorMessage.SmsLockoutMessage} {minutes} րոպեից։"
                : $"{ErrorMessage.SmsLockoutMessage} {seconds} վայրկյանից։";

            throw new RestApiResponseException(message);
        }

        return await _verificationCodeService.SendAsync(user, subscriberId, null, contactType, codeType, cancellationToken);
    }

    public async Task<Result> CheckVerificationCodeAsync(CheckVerificationCodeCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.UserId))
            throw new RestApiResponseException("User ID is required.");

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
                throw new RestApiResponseException("Invalid contact type.");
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

        var token = await _userManager.GenerateTwoFactorTokenAsync(user, TokenOptions.DefaultPhoneProvider);

        await _smsSenderService.SendMessage(user.PhoneNumber, $"Your verification code is: {token}");

        var resendTime = _dateTime.Now.AddMinutes(2);

        return new SmsResponse
        {
            Success = true,
            Code = token,
            ResendTime = resendTime
        };
    }

    public async Task VerifyOneTimeCodeAsync(VerifyCodeCommand request, CancellationToken cancellationToken = default)
    {
        var userId = _currentUserService.Id;
        if (string.IsNullOrWhiteSpace(userId))
            throw new RestApiResponseException("User is not authenticated.");

        var user = await _userManager.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken) ??
                   throw new RestApiResponseException("User not found.");

        var isValid = await _userManager.VerifyTwoFactorTokenAsync(user, TokenOptions.DefaultPhoneProvider, request.Code);
        if (!isValid)
            throw new RestApiResponseException("Invalid or expired code.");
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
