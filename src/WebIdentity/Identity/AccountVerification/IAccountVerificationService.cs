using ArtsakhApp.Application.VerificationCodes.Models.Commands;
using ArtsakhApp.Application.VerificationCodes.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.WebIdentity.Identity.AccountVerification;

public interface IAccountVerificationService
{
    Task<SmsResponse> SendVerificationCodeAsync(string userId, string subscriberId, VerificationCodeType type, CancellationToken cancellationToken);
    Task CheckVerificationCodeAsync(CheckVerificationCodeCommand request, CancellationToken cancellationToken);
}
