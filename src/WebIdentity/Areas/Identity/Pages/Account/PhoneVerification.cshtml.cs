using ArtsakhApp.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application.TempUsers;
using ArtsakhApp.WebIdentity.Identity.AccountVerification;
using ArtsakhApp.Application.VerificationCodes.Models.Commands;

namespace ArtsakhApp.WebIdentity.Areas.Identity.Pages.Account;

public class PhoneVerification : PageModel
{
    private readonly IAccountVerificationService _accountVerificationService;
    private readonly ITempUserService _tempUserService;
    public PhoneVerification(
        IAccountVerificationService accountVerificationService,
        ITempUserService tempUserService)
    {
        _accountVerificationService = accountVerificationService;
        _tempUserService = tempUserService;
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

        var subscriberId = TempData["SubscriberId"]?.ToString() ?? Guid.NewGuid().ToString();
        TempData["SubscriberId"] = subscriberId;
        TempData.Keep("TempUserId");
        TempData.Keep("SubscriberId");

        if (!TempData.TryGetValue("ResendTime", out var stored) ||
            !DateTime.TryParse(stored?.ToString(), out var storedResendTime) ||
            storedResendTime <= DateTime.UtcNow)
        {
            var response = await _accountVerificationService.SendVerificationCodeAsync(
                tempUserId,
                subscriberId,
                VerificationCodeType.RegistrationPhoneNumberVerify,
                cancellationToken
            );

            if (response == null || response.Value == null)
            {
                ViewData["ErrorMessage"] = response?.Error?.Message;
                return Page();
            }

            TempData["ResendTime"] = response.Value!.ResendTime;
            storedResendTime = response.Value!.ResendTime;

            return RedirectToPage(new { code = response.Value!.Code });
        }

        ResendSecondsRemaining = Math.Max(0, (int)(storedResendTime - DateTime.UtcNow).TotalSeconds);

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

        var request = new CheckVerificationCodeCommand
        {
            UserId = tempUserId,
            SubscriberId = subscriberId,
            Code = OtpCode,
            ContactType = ContactType.Phone,
            CodeType = VerificationCodeType.RegistrationPhoneNumberVerify
        };

        try
        {
            await _accountVerificationService.CheckVerificationCodeAsync(request, cancellationToken);
            TempData.Remove("ResendTime");

            if (!tempUserData.EmailConfirmed)
            {
                return RedirectToPage("./EmailVerification");
            }

            return RedirectToPage("./Login");
        }
        catch (RestApiResponseException ex)
        {
            ViewData["ErrorMessage"] = ex.Message;
        }
        catch
        {
            ViewData["ErrorMessage"] = "Произошла непредвиденная ошибка. Попробуйте ещё раз.";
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

        var response = await _accountVerificationService.SendVerificationCodeAsync(
            tempUserId,
            subscriberId,
            VerificationCodeType.RegistrationPhoneNumberVerify,
            cancellationToken
        );

        if (response == null || response.Value == null)
        {
            ViewData["ErrorMessage"] = response?.Error?.Message;
            return Page();
        }

        TempData["ResendTime"] = response.Value!.ResendTime;
        TempData.Keep("TempUserId");
        TempData.Keep("SubscriberId");
        TempData.Keep("ResendTime");

        ResendSecondsRemaining = Math.Max(0, (int)(response.Value!.ResendTime - DateTime.UtcNow).TotalSeconds);

        return RedirectToPage(new { code = response.Value!.Code });
    }
}
