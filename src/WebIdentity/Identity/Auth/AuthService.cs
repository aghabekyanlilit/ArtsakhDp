using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.WebIdentity.Identity.Auth.Models.Commands;
using Microsoft.AspNetCore.Identity;

namespace ArtsakhApp.WebIdentity.Identity.Auth;

public class AuthService(
    UserManager<User> userManager) : IAuthService
{
    public async Task ChangePasswordAsync(ChangePasswordCommand request, CancellationToken cancellationToken)
    {
        if (request.NewPassword != request.ConfirmPassword)
        {
            throw new RestApiResponseException("Նոր գաղտնաբառը և հաստատումը չեն համընկնում։");
        }

        var user = await userManager.FindByNameAsync(request.Username)
            ?? throw new NotFoundException(nameof(User), request.Username);

        var result = await userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);

        if (!result.Succeeded)
        {
            throw new RestApiResponseException(ErrorMessage.PasswordChangeFailed);
        }

        await userManager.UpdateSecurityStampAsync(user);
    }

    public async Task ChangeForgottenPasswordAsync(ChangeForgottenPasswordCommand request, CancellationToken cancellationToken)
    {
        if (request.NewPassword != request.ConfirmPassword)
        {
            throw new RestApiResponseException("Նոր գաղտնաբառը և հաստատումը չեն համընկնում։");
        }

        var user = await userManager.FindByNameAsync(request.Username)
            ?? throw new NotFoundException(nameof(User), request.Username);

        var isValid = await userManager.VerifyChangePhoneNumberTokenAsync(user, request.SmsCode, user.PhoneNumber!);
        if (!isValid)
        {
            throw new RestApiResponseException("տրամադրվել է անվավեր SMS հաստատման կոդ");
        }

        var resetToken = await userManager.GeneratePasswordResetTokenAsync(user);
        var resetPasswordResult = await userManager.ResetPasswordAsync(user, resetToken, request.NewPassword);

        if (!resetPasswordResult.Succeeded)
        {
            throw new RestApiResponseException("գաղտնաբառը վերականգնելը չհաջողվեց, փորձեք կրկին մի փոքր ուշ");
        }

        await userManager.ResetAccessFailedCountAsync(user);
        await userManager.SetLockoutEndDateAsync(user, null);
        await userManager.UpdateSecurityStampAsync(user);
    }

    public async Task ResetPasswordAsync(ResetPasswordCommand request, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(request.UserId)
            ?? throw new NotFoundException(nameof(User), request.UserId);

        if (user.DisableDate != null)
            throw new RestApiResponseException("Cannot reset password of a deactivated employee.");

        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        var validToken = token.Replace(' ', '+');
        var result = await userManager.ResetPasswordAsync(user, validToken, request.NewPassword);

        await userManager.ResetAccessFailedCountAsync(user);
        await userManager.SetLockoutEndDateAsync(user, null);

        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new RestApiResponseException(errors);
        }
    }
}
