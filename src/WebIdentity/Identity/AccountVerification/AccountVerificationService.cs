using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application.TempUsers;
using ArtsakhApp.Application.VerificationCodes;
using ArtsakhApp.Application.VerificationCodes.Models.Commands;
using ArtsakhApp.Application.VerificationCodes.Models.Responses;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using SendGrid.Helpers.Errors.Model;

namespace ArtsakhApp.WebIdentity.Identity.AccountVerification;

public class AccountVerificationService : IAccountVerificationService
{
    private readonly UserManager<User> _userManager;
    private readonly IVerificationCodeService _verificationCodeService;
    private readonly ITempUserService _tempUserService;

    public AccountVerificationService(
        UserManager<User> userManager,
        IVerificationCodeService verificationCodeService,
        ITempUserService tempUserService)
    {
        _userManager = userManager;
        _verificationCodeService = verificationCodeService;
        _tempUserService = tempUserService;
    }

    public async Task<SmsResponse> SendVerificationCodeAsync(string userId, string subscriberId, VerificationCodeType codeType, CancellationToken cancellationToken)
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

        return await _verificationCodeService.SendAsync(user, subscriberId, contactType, codeType, cancellationToken);
    }

    public async Task CheckVerificationCodeAsync(CheckVerificationCodeCommand request, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(request.UserId)
         ?? throw new NotFoundException(nameof(User));

        var isValid = await _verificationCodeService.CheckAsync(request, cancellationToken);

        if (!isValid)
            throw new RestApiResponseException("Invalid verification attempt.");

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
