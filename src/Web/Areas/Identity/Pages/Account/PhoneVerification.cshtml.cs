using ArtsakhApp.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application.TempUsers;
using ArtsakhApp.Application.Identity.AccountVerification;
using ArtsakhApp.Application.VerificationCodes.Models.Commands;
using ArtsakhApp.Web.Services;

namespace ArtsakhApp.Web.Areas.Identity.Pages.Account;

public class PhoneVerification : PageModel
{
    private readonly IAccountVerificationService _accountVerificationService;
    private readonly ITempUserService _tempUserService;
    private readonly SharedResourceService _sharedLocalizer;
    public PhoneVerification(
        IAccountVerificationService accountVerificationService,
        ITempUserService tempUserService,
        SharedResourceService sharedResourceService)
    {
        _accountVerificationService = accountVerificationService;
        _tempUserService = tempUserService;
        _sharedLocalizer = sharedResourceService;
    }

    public string PhoneNumber { get; set; }
    public int ResendSecondsRemaining { get; set; }

    [BindProperty]
    public string OtpCode { get; set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var tempUserId = TempData["TempUserId"]?.ToString();
        if (string.IsNullOrWhiteSpace(tempUserId))
            return RedirectToPage("./Registration");

        var tempUserData = await _tempUserService.GetTempUserDataAsync(tempUserId, cancellationToken);
        PhoneNumber = tempUserData.FullPhoneNumber;

        if (!TempData.TryGetValue("SubscriberId", out var subscriber) || string.IsNullOrWhiteSpace(subscriber?.ToString()))
        {
            subscriber = Guid.NewGuid().ToString();
            TempData["SubscriberId"] = subscriber;
        }

        var subscriberId = subscriber.ToString();

        TempData.Keep("TempUserId");
        TempData.Keep("SubscriberId");

        if (!TempData.TryGetValue("ResendTime", out var stored) ||
           !DateTime.TryParse(stored?.ToString(), out var storedResendTime))
        {
            var code = await TrySendVerificationCodeAsync(tempUserId, subscriberId!, VerificationCodeType.RegistrationPhoneNumberVerify, cancellationToken);

            return code == null ? Page() : RedirectToPage(new { code });
        }
        else
        {
            ResendSecondsRemaining = Math.Max(0, (int)(storedResendTime - DateTime.UtcNow).TotalSeconds);
            TempData.Keep("ResendTime");
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        var tempUserId = TempData["TempUserId"]?.ToString();
        var subscriberId = TempData["SubscriberId"]?.ToString();

        if (string.IsNullOrWhiteSpace(tempUserId) || string.IsNullOrWhiteSpace(subscriberId))
            return RedirectToPage("./Registration");

        TempData.Keep("TempUserId");
        TempData.Keep("SubscriberId");

        var tempUserData = await _tempUserService.GetTempUserDataAsync(tempUserId, cancellationToken);
        PhoneNumber = tempUserData.FullPhoneNumber;

        try
        {
            var request = new CheckVerificationCodeCommand
            {
                UserId = tempUserId,
                SubscriberId = subscriberId,
                Code = OtpCode,
                ContactType = ContactType.Phone,
                CodeType = VerificationCodeType.RegistrationPhoneNumberVerify
            };

            var response = await _accountVerificationService.CheckVerificationCodeAsync(request, cancellationToken);
            if (response.Succeeded)
            {
                TempData.Remove("ResendTime");
                TempData.Remove("SubscriberId");

                if (tempUserData.EmailConfirmed)
                {
                    TempData["SuccessMessage"] = _sharedLocalizer.Get("PhoneConfirmedSuccess");
                    return RedirectToPage("./Login");
                }

                return RedirectToPage("./EmailVerification");
            }

            ViewData["ErrorMessage"] = _sharedLocalizer.Get(response?.Error?.Code ?? "UnexpectedError");
        }
        catch (RestApiResponseException ex)
        {
            ViewData["ErrorMessage"] = _sharedLocalizer.Get(ex.Message);
        }
        catch
        {
            ViewData["ErrorMessage"] = _sharedLocalizer.Get("UnexpectedError");
        }

        TempData.Keep("ResendTime");

        if (TempData.TryGetValue("ResendTime", out var stored) &&
            DateTime.TryParse(stored?.ToString(), out var storedResendTime))
        {
            ResendSecondsRemaining = Math.Max(0, (int)(storedResendTime - DateTime.UtcNow).TotalSeconds);
            TempData.Keep("ResendTime");
        }

        return Page();
    }

    public async Task<IActionResult> OnPostResendAsync(CancellationToken cancellationToken)
    {
        var tempUserId = TempData["TempUserId"]?.ToString();
        var subscriberId = TempData["SubscriberId"]?.ToString();

        if (string.IsNullOrWhiteSpace(tempUserId) || string.IsNullOrWhiteSpace(subscriberId))
            return RedirectToPage("./Registration");

        var code = await TrySendVerificationCodeAsync(tempUserId, subscriberId, VerificationCodeType.RegistrationPhoneNumberVerify, cancellationToken);

        TempData.Keep("TempUserId");
        TempData.Keep("SubscriberId");
        TempData.Keep("ResendTime");

        return code == null ? Page() : RedirectToPage(new { code });
    }

    private async Task<string?> TrySendVerificationCodeAsync(
       string tempUserId,
       string subscriberId,
       VerificationCodeType type,
       CancellationToken cancellationToken)
    {
        try
        {
            var response = await _accountVerificationService.SendVerificationCodeAsync(
                userId: tempUserId,
                subscriberId: subscriberId,
                type: type,
                cancellationToken: cancellationToken
            );

            if (!response.Succeeded)
            {
                ViewData["ErrorMessage"] = _sharedLocalizer.Get(response?.Error?.Code ?? "UnknownError");
                return null;
            }

            TempData["ResendTime"] = response.Value!.ResendTime;
            TempData.Keep("ResendTime");

            ResendSecondsRemaining = Math.Max(0, (int)(response.Value.ResendTime - DateTime.UtcNow).TotalSeconds);
            return response.Value.Code;
        }
        catch (RestApiResponseException ex)
        {
            ViewData["ErrorMessage"] = _sharedLocalizer.Get(ex.Message);
            return null;
        }
        catch (Exception)
        {
            ViewData["ErrorMessage"] = _sharedLocalizer.Get("UnexpectedError");
            return null;
        }
    }
}
