using ArtsakhApp.Application.VerificationCodes.Models;
using ArtsakhApp.Application.VerificationCodes.Responses;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.VerificationCodes;
public interface IVerificationCodeService
{
    Task<DateTime> CreateAsync(CreateVerificationCodeRequest request, User user, CancellationToken cancellationToken = default);
    Task<SmsResponse> SendAsync(User user, string subscriberId, ContactType contactType, VerificationCodeType verificationCodeType, CancellationToken cancellationToken = default);
    Task<bool> CheckAsync(CheckVerificationCodeRequest request, CancellationToken cancellationToken = default);
}
