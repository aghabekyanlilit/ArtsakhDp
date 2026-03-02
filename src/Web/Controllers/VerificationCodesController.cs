using ArtsakhApp.Application.ContactVerificationRequest;
using ArtsakhApp.Application.ContactVerificationRequest.Models.Commands;
using ArtsakhApp.Application.VerificationCodes;
using ArtsakhApp.Application.VerificationCodes.Models.Commands;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;

namespace ArtsakhApp.Web.Controllers;

[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
public class VerificationCodesController(
    IContactVerificationRequestService contactVerificationRequestService,
    IVerificationCodeService verificationCodeService) : ApiControllerBase
{
    [HttpPost("request-phone-change-code")]
    public async Task<IActionResult> RequestPhoneChangeVerification(
       [FromBody] RequestPhoneChangeVerificationCommand request,
       CancellationToken cancellationToken)
    {
        var response = await contactVerificationRequestService.RequestPhoneChangeVerificationAsync(request, cancellationToken);
        return Ok(response);
    }

    [HttpPost("request-email-change-code")]
    public async Task<IActionResult> RequestEmailChangeVerification(
        [FromBody] RequestEmailChangeVerificationCommand request,
        CancellationToken cancellationToken)
    {
        var response = await contactVerificationRequestService.RequestEmailChangeVerificationAsync(request, cancellationToken);
        return Ok(response);
    }

    [HttpPost("check-code")]
    public async Task<IActionResult> CheckVerificationCode(
        [FromBody] CheckVerificationCodeCommand request,
        CancellationToken cancellationToken)
    {
        var result = await verificationCodeService.CheckAsync(request, cancellationToken);
        return Ok(result);
    }
}
