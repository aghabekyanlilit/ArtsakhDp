using ArtsakhApp.Application.ContactVerificationRequest.Models.Commands;
using ArtsakhApp.Application.VerificationCodes.Models.Responses;

namespace ArtsakhApp.Application.ContactVerificationRequest;
public interface IContactVerificationRequestService
{
    Task<SmsResponse> RequestPhoneChangeVerificationAsync(RequestPhoneChangeVerificationCommand request, CancellationToken cancellationToken);
    Task<SmsResponse> RequestEmailChangeVerificationAsync(RequestEmailChangeVerificationCommand request, CancellationToken cancellationToken);
}
