using ArtsakhApp.Application.VerificationCodes.Models;
using ArtsakhApp.Application.VerificationCodes.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.WebIdentity.Identity.AccountVerification;

public interface IAccountVerificationService
{
    Task<SmsResponse> SendVerificationCodeAsync(string userId, string subscriberId, VerificationCodeType type, CancellationToken cancellationToken);
    Task CheckVerificationCodeAsync(CheckVerificationCodeRequest request, CancellationToken cancellationToken);
}
