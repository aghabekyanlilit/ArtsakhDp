using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.ContactVerificationRequest.Models.Commands;
using ArtsakhApp.Application.VerificationCodes.Models.Responses;

namespace ArtsakhApp.Application.ContactVerificationRequest;
public interface IContactVerificationRequestService
{
    Task<Result<SmsResponse>> RequestPhoneChangeVerificationAsync(
        RequestPhoneChangeVerificationCommand request,
        CancellationToken cancellationToken);
    Task<Result<SmsResponse>> RequestEmailChangeVerificationAsync(
        RequestEmailChangeVerificationCommand request, 
        CancellationToken cancellationToken);
    Task<Result<SmsResponse>> RequestIdentityVerificationAsync(
        RequestIdentityVerificationCommand request,
        CancellationToken cancellationToken);
    Task<Result<bool>> VerifyIdentityAsync(
        VerifyIdentityCommand request,
        CancellationToken cancellationToken);
}
