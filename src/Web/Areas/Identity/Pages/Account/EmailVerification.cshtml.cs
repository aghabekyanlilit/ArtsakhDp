using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application.TempUsers;
using ArtsakhApp.Application.VerificationCodes.Models.Commands;
using ArtsakhApp.Domain.Enums;
using ArtsakhApp.Application.Identity.AccountVerification;
using ArtsakhApp.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ArtsakhApp.Web.Areas.Identity.Pages.Account;

public class EmailVerification : PageModel
{
    private readonly IAccountVerificationService _accountVerificationService;
    private readonly ITempUserService _tempUserService;
    private readonly SharedResourceService _sharedLocalizer;

    public EmailVerification(
        IAccountVerificationService accountVerificationService,
        ITempUserService tempUserService,
        SharedResourceService sharedLocalizer)
    {
        _accountVerificationService = accountVerificationService;
        _tempUserService = tempUserService;
        _sharedLocalizer = sharedLocalizer;
    }

    public string Email { get; set; }
    public int ResendSecondsRemaining { get; set; }
    [BindProperty] public string OtpCode { get; set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var tempUserId = TempData["TempUserId"]?.ToString();
        if (string.IsNullOrWhiteSpace(tempUserId))
            return RedirectToPage("./Registration");

        var tempUserData = await _tempUserService.GetTempUserDataAsync(tempUserId, cancellationToken);
        Email = tempUserData.Email;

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
            var code = await TrySendVerificationCodeAsync(tempUserId, subscriberId!, VerificationCodeType.EmailVerification, cancellationToken);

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
        Email = tempUserData.Email;

        try
        {
            var request = new CheckVerificationCodeCommand
            {
                UserId = tempUserId,
                SubscriberId = subscriberId,
                Code = OtpCode,
                ContactType = ContactType.Email,
                CodeType = VerificationCodeType.EmailVerification
            };

            var response = await _accountVerificationService.CheckVerificationCodeAsync(request, cancellationToken);

            if (response.Succeeded)
            {
                TempData.Remove("ResendTime");
                TempData.Remove("SubscriberId");
                TempData["SuccessMessage"] = _sharedLocalizer.Get("RegistrationCompletedSuccess");
                return RedirectToPage("./Login");
            }

            ViewData["ErrorMessage"] = _sharedLocalizer.Get(response?.Error?.Code ?? "UnexpectedError");
        }
        catch (RestApiResponseException ex)
        {
            ViewData["ErrorMessage"] = _sharedLocalizer.Get(ex.Message);
        }
        catch (Exception)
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

        var code = await TrySendVerificationCodeAsync(tempUserId, subscriberId, VerificationCodeType.EmailVerification, cancellationToken);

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
                ViewData["ErrorMessage"] = _sharedLocalizer.Get(response?.Error?.Code ?? "UnexpectedError");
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
