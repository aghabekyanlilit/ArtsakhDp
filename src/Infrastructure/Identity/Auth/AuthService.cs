using ArtsakhApp.Application.Identity.Auth;
﻿using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Application.ActionHistories;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;
using ArtsakhApp.Application.Identity.Auth.Models.Commands;
using Microsoft.AspNetCore.Identity;

namespace ArtsakhApp.Infrastructure.Identity.Auth;

public class AuthService(
    UserManager<User> userManager,
    IActionHistoryService actionHistoryService,
    IUserTokenService userTokenService) : IAuthService
{
    public async Task ValidateCurrentPasswordAsync(ValidatePasswordCommand request, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByNameAsync(request.Username)
            ?? throw new NotFoundException(nameof(User), request.Username);

        var isValid = await userManager.CheckPasswordAsync(user, request.CurrentPassword);
        if (!isValid)
            throw new RestApiResponseException(ErrorMessage.PasswordChangeFailed);
    }

    public async Task ChangePasswordAsync(ChangePasswordCommand request, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByNameAsync(request.Username)
            ?? throw new NotFoundException(nameof(User), request.Username);

        var result = await userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);

        if (!result.Succeeded)
        {
            throw new RestApiResponseException(ErrorMessage.PasswordChangeFailed);
        }

        await userTokenService.RevokeUserTokensAsync(user.Id, cancellationToken);
        await userManager.UpdateSecurityStampAsync(user);

        await actionHistoryService.CreateAsync(
            entityId: Guid.Parse(user.Id),
            entityType: EntityType.User,
            eventType: HistoryEventType.PasswordChanged,
            targetDisplayName: user.UserName,
            comment: "User changed their password",
            cancellationToken: cancellationToken
        );
    }

    public async Task ChangeForgottenPasswordAsync(ChangeForgottenPasswordCommand request, CancellationToken cancellationToken)
    {
        if (request.NewPassword != request.ConfirmPassword)
        {
            throw new RestApiResponseException(ErrorMessage.InvalidPasswordConfirm);
        }

        var user = await userManager.FindByNameAsync(request.Username)
            ?? throw new NotFoundException(nameof(User), request.Username);

        var isValid = await userManager.VerifyChangePhoneNumberTokenAsync(user, request.SmsCode, user.PhoneNumber!);
        if (!isValid)
        {
            throw new RestApiResponseException(ErrorMessage.InvalidCode);
        }

        var resetToken = await userManager.GeneratePasswordResetTokenAsync(user);
        var resetPasswordResult = await userManager.ResetPasswordAsync(user, resetToken, request.NewPassword);

        if (!resetPasswordResult.Succeeded)
        {
            throw new RestApiResponseException(ErrorMessage.PasswordResetFailed);
        }

        await userManager.ResetAccessFailedCountAsync(user);
        await userManager.SetLockoutEndDateAsync(user, null);
        await userTokenService.RevokeUserTokensAsync(user.Id, cancellationToken);
        await userManager.UpdateSecurityStampAsync(user);

        await actionHistoryService.CreateAsync(
            entityId: Guid.Parse(user.Id),
            entityType: EntityType.User,
            eventType: HistoryEventType.PasswordForgotReset,
            targetDisplayName: user.UserName,
            comment: "User reset forgotten password via SMS verification",
            cancellationToken: cancellationToken
        );
    }

    public async Task ResetPasswordAsync(ResetPasswordCommand request, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(request.UserId)
            ?? throw new NotFoundException(nameof(User), request.UserId);

        if (user.DisableDate != null)
            throw new RestApiResponseException(ErrorMessage.DeactivatedEmployeePasswordReset);

        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        var validToken = token.Replace(' ', '+');
        var result = await userManager.ResetPasswordAsync(user, validToken, request.NewPassword);

        await userManager.ResetAccessFailedCountAsync(user);
        await userManager.SetLockoutEndDateAsync(user, null);
        await userTokenService.RevokeUserTokensAsync(user.Id, cancellationToken);

        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new RestApiResponseException(errors);
        }

        await actionHistoryService.CreateAsync(
            entityId: Guid.Parse(user.Id),
            entityType: EntityType.User,
            eventType: HistoryEventType.PasswordAdminReset,
            targetDisplayName: user.UserName,
            comment: $"Password reset by employee",
            cancellationToken: cancellationToken
        );
    }
}
