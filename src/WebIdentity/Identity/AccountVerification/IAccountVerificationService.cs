using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.VerificationCodes.Models.Commands;
using ArtsakhApp.Application.VerificationCodes.Models.Responses;
using ArtsakhApp.Domain.Enums;
using ArtsakhApp.WebIdentity.Identity.AccountVerification.Models.Commands;

namespace ArtsakhApp.WebIdentity.Identity.AccountVerification;

public interface IAccountVerificationService
{
    Task<Result<SmsResponse>> SendVerificationCodeAsync(string userId, string subscriberId, VerificationCodeType type, CancellationToken cancellationToken);
    Task<Result> CheckVerificationCodeAsync(CheckVerificationCodeCommand request, CancellationToken cancellationToken);
    Task<SmsResponse> SendOneTimeCodeAsync(CancellationToken cancellationToken = default);
    Task VerifyOneTimeCodeAsync(VerifyCodeCommand request, CancellationToken cancellationToken = default);
}
