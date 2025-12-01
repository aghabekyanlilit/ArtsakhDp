using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.VerificationCodes.Models;
using ArtsakhApp.Application.VerificationCodes.Models.Commands;
using ArtsakhApp.Application.VerificationCodes.Models.Responses;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.VerificationCodes;
public interface IVerificationCodeService
{
    Task<Result<DateTimeOffset>> CreateAsync(CreateVerificationCodeCommand request, User user, CancellationToken cancellationToken = default);
    Task<Result<SmsResponse>> SendAsync(User user, string subscriberId, string? contact, ContactType contactType, VerificationCodeType verificationCodeType, CancellationToken cancellationToken = default);
    Task<Result<bool>> CheckAsync(CheckVerificationCodeCommand request, CancellationToken cancellationToken = default);
}
