// using Microsoft.AspNetCore.Authorization;
// using Microsoft.AspNetCore.Mvc;
// using OpenIddict.Validation.AspNetCore;
//
// namespace WebCustomerIdentity.Controllers;
//
// public class AccountsController : ApiControllerBase
// {
//
//     #region ResetPassword
//
//     [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
//     [ProducesResponseType(typeof(ForgotPasswordResponse), StatusCodes.Status200OK)]
//     [AllowAnonymous]
//     [HttpPost("password/forgot")]
//     public async Task<IActionResult> ForgotPassword(ForgotPasswordCommand request)
//     {
//         var response = await Mediator.Send(request);
//         return Ok(response);
//     }
//     
//     [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
//     [ProducesResponseType(typeof(SmsVerificationResponse), StatusCodes.Status200OK)]
//     [AllowAnonymous]
//     [HttpPost("password/verify-sms")]
//     public async Task<IActionResult> VerifySmsCode(VerifySmsCodeForPasswordResetCommand request)
//     {
//         var response = await Mediator.Send(request);
//         return Ok(response);
//     }
//
//     [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
//     [ProducesResponseType(StatusCodes.Status200OK)]
//     [AllowAnonymous]
//     [HttpPost("password/reset")]
//     public async Task<IActionResult> ResetPassword(ResetPasswordCommand request)
//     {
//         var response = await Mediator.Send(request);
//         return Ok(response);
//     }
//
//     #endregion
//
//     #region EmailConfirm
//
//     [ProducesResponseType(typeof(SendConfirmationEmailResponse), StatusCodes.Status200OK)]
//     [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
//     [HttpPost("sendConfirmationEmail")]
//     public async Task<IActionResult> SendConfirmationEmail()
//     {
//         var response = await Mediator.Send(new SendConfirmationEmailCommand());
//         return Ok(response);
//     }
//
//     [AllowAnonymous]
//     [HttpPatch("confirm-email")]
//     public async Task<IActionResult> ConfirmEmail(ConfirmEmailCommand command)
//     {
//         var response = await Mediator.Send(command);
//         return Ok(response);
//     }
//
//
//     [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
//     [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
//     [HttpPost("updateEmail")]
//     public async Task<IActionResult> UpdateEmail(UpdateEmailCommand request)
//     {
//         var response = await Mediator.Send(request);
//         return Ok(response);
//     }
//
//     [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
//     [ProducesResponseType(typeof(EmailConfirmedResponse), StatusCodes.Status200OK)]
//     [Authorize]
//     [HttpGet("getEmailConfirmStatus")]
//     public async Task<IActionResult> GetEmailConfirmStatus()
//     {
//         var response = await Mediator.Send(new GetEmailConfirmedStatusQuery());
//         return Ok(response);
//     }
//
//     #endregion
//
//
//     [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Roles = Role.WebClient)]
//     [HttpPost("adminResetPassword")]
//     public async Task<IActionResult> AdminResetPassword(AdminResetPasswordCommand request)
//     {
//         var response = await Mediator.Send(request);
//         return Ok(response);
//     }
//
//
//     [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme, Roles = Role.WebClient)]
//     [HttpPost("setLockout")]
//     public async Task<IActionResult> SetLockout(SetLockoutCommand request)
//     {
//         var response = await Mediator.Send(request);
//         return Ok(response);
//     }
// }
