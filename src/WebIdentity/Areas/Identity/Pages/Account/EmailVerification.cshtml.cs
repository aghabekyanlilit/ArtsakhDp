using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application.TempUsers;
using ArtsakhApp.Application.VerificationCodes.Models;
using ArtsakhApp.Application.VerificationCodes.Models.Commands;
using ArtsakhApp.Domain.Enums;
using ArtsakhApp.WebIdentity.Identity.AccountVerification;
using ArtsakhApp.WebIdentity.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ArtsakhApp.WebIdentity.Areas.Identity.Pages.Account;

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
        {
            return RedirectToPage("./Registration");
        }

        var tempUserData = await _tempUserService.GetTempUserDataAsync(tempUserId, cancellationToken);
        Email = tempUserData.Email;

        var subscriberId = TempData["SubscriberId"] as string;

        if (string.IsNullOrEmpty(subscriberId))
        {
            subscriberId = Guid.NewGuid().ToString();
            TempData["SubscriberId"] = subscriberId;
        }

        TempData.Keep("TempUserId");
        TempData.Keep("SubscriberId");

        if (!TempData.TryGetValue("ResendTime", out var stored) ||
            !DateTime.TryParse(stored?.ToString(), out var storedResendTime) ||
            storedResendTime <= DateTime.UtcNow)
        {
            var response = await _accountVerificationService.SendVerificationCodeAsync(
                userId: tempUserId,
                subscriberId: subscriberId,
                type: VerificationCodeType.EmailVerification,
                cancellationToken: cancellationToken
            );

            if (response == null || response.Value == null)
            {
                ViewData["ErrorMessage"] = response?.Error?.Message;
                return Page();
            }

            TempData["ResendTime"] = response.Value!.ResendTime;
            storedResendTime = response.Value!.ResendTime;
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

            await _accountVerificationService.CheckVerificationCodeAsync(request, cancellationToken);

            return RedirectToPage($"./Login");
        }
        catch (RestApiResponseException ex)
        {
            ViewData["ErrorMessage"] = ex.Message;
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

        var response = await _accountVerificationService.SendVerificationCodeAsync(
            userId: tempUserId,
            subscriberId: subscriberId,
            type: VerificationCodeType.EmailVerification,
            cancellationToken: cancellationToken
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

        return RedirectToPage();
    }
}
