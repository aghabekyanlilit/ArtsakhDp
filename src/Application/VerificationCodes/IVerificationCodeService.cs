using ArtsakhApp.Application.VerificationCodes.Models;
using ArtsakhApp.Application.VerificationCodes.Models.Commands;
using ArtsakhApp.Application.VerificationCodes.Models.Responses;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.VerificationCodes;
public interface IVerificationCodeService
{
    Task<DateTime> CreateAsync(CreateVerificationCodeCommand request, User user, CancellationToken cancellationToken = default);
    Task<SmsResponse> SendAsync(User user, string subscriberId, string? contact, ContactType contactType, VerificationCodeType verificationCodeType, CancellationToken cancellationToken = default);
    Task<bool> CheckAsync(CheckVerificationCodeCommand request, CancellationToken cancellationToken = default);
}
