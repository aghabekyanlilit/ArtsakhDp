using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.ContactVerificationRequest;
using ArtsakhApp.Application.ContactVerificationRequest.Models.Commands;
using ArtsakhApp.Application.VerificationCodes;
using ArtsakhApp.Application.VerificationCodes.Models.Commands;
using ArtsakhApp.Application.VerificationCodes.Models.Responses;
using ArtsakhApp.Domain._Common;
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
    [ProducesResponseType(typeof(Result<SmsResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RequestPhoneChangeVerification(
       [FromBody] RequestPhoneChangeVerificationCommand request,
       CancellationToken cancellationToken)
    {
        var response = await contactVerificationRequestService.RequestPhoneChangeVerificationAsync(request, cancellationToken);
        return Ok(response);
    }

    [HttpPost("request-email-change-code")]
    [ProducesResponseType(typeof(Result<SmsResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RequestEmailChangeVerification(
        [FromBody] RequestEmailChangeVerificationCommand request,
        CancellationToken cancellationToken)
    {
        var response = await contactVerificationRequestService.RequestEmailChangeVerificationAsync(request, cancellationToken);
        return Ok(response);
    }

    [HttpPost("request-identity-verification-code")]
    [ProducesResponseType(typeof(Result<SmsResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RequestIdentityVerification(
        [FromBody] RequestIdentityVerificationCommand request,
        CancellationToken cancellationToken)
    {
        var response = await contactVerificationRequestService.RequestIdentityVerificationAsync(request, cancellationToken);
        return Ok(response);
    }

    [HttpPost("verify-identity")]
    [ProducesResponseType(typeof(Result<bool>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> VerifyIdentity(
        [FromBody] VerifyIdentityCommand request,
        CancellationToken cancellationToken)
    {
        var result = await contactVerificationRequestService.VerifyIdentityAsync(request, cancellationToken);
        return Ok(result);
    }

    [HttpPost("check-code")]
    [ProducesResponseType(typeof(Result<bool>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CheckVerificationCode(
        [FromBody] CheckVerificationCodeCommand request,
        CancellationToken cancellationToken)
    {
        var result = await verificationCodeService.CheckAsync(request, cancellationToken);
        return Ok(result);
    }
}
