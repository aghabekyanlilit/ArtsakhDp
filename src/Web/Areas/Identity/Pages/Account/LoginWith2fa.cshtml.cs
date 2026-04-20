using System.ComponentModel.DataAnnotations;
using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application._Settings;
using ArtsakhApp.Application._Settings.Models;
using ArtsakhApp.Application.EmailSender;
using ArtsakhApp.Application.EmailTemplates;
using ArtsakhApp.Application.TimeProvider;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Web.Resources;
using ArtsakhApp.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ArtsakhApp.Web.Areas.Identity.Pages.Account;

public class LoginWith2fa : PageModel
{
    private readonly SignInManager<User> _signInManager;
    private readonly IConfiguration _configuration;
    private readonly ILogger<LoginWith2fa> _logger;
    private readonly IDateTime _dateTime;
    private readonly SharedResourceService _sharedLocalizer;
    private readonly UserManager<User> _userManager;
    private readonly IEmailSenderService _emailSenderService;
    private readonly VerificationCodeSetting _verificationCodeSetting;

    public int TwoFactorCodeSendLimitMinutes => 2;

    public LoginWith2fa(
        SignInManager<User> signInManager,
        IConfiguration configuration,
        ILogger<LoginWith2fa> logger,
        IDateTime dateTime,
        SharedResourceService sharedLocalizer,
        UserManager<User> userManager,
        IEmailSenderService emailSenderService,
        IApplicationSettings settings
    )
    {
        _signInManager = signInManager;
        _configuration = configuration;
        _logger = logger;
        _dateTime = dateTime;
        _sharedLocalizer = sharedLocalizer;
        _userManager = userManager;
        _emailSenderService = emailSenderService;
        _verificationCodeSetting = settings.VerificationCodeSetting;
    }

    [Required(ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = ValidationMessage.Required)]
    [BindProperty] public string TwoFactorCode { get; set; }

    [BindProperty] public int LockSmsTillSeconds { get; set; }
    [BindProperty(SupportsGet = true)]
    public string UserId { get; set; }

    [BindProperty(SupportsGet = true)]
    public string Code { get; set; }

    [BindProperty(SupportsGet = true)]
    public string ReturnUrl { get; set; }
    public async Task<IActionResult> OnGetAsync(string? returnUrl = null)
    {
        ReturnUrl = returnUrl!;

        if (string.IsNullOrEmpty(UserId))
            return RedirectToPage("./Login");

        var user = await _userManager.FindByIdAsync(UserId);

        if (user == null)
            return RedirectToPage("./Login");

        if (await HandleLockoutAsync(user))
            return Page();

        // Send code ONLY once (no redirect!)
        if (TempData["CodeSent"] == null)
        {
            Code = await SendCodeIfNeededAsync(user) ?? string.Empty;
            if (string.IsNullOrEmpty(Code))
            {
                return Page();
            }
            TempData["SentCode"] = Code;
            TempData["CodeSent"] = true;
        }
        else
        {
            Code = TempData["SentCode"] as string ?? string.Empty;
        }

        SetLockoutCountdown(user);
        TempData.Keep("CodeSent");
        TempData.Keep("SentCode");

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        ReturnUrl = returnUrl!;

        if (string.IsNullOrEmpty(UserId))
            return RedirectToPage("./Login");

        var user = await _userManager.FindByIdAsync(UserId);
        if (user == null)
            return RedirectToPage("./Login");

        if (!ModelState.IsValid)
        {
            SetLockoutCountdown(user);
            return Page(); // ❗ no redirect
        }

        if (user.TwoFactorVerifyFailedAttempts >= _verificationCodeSetting.IdentityVerifyMaxAttempts)
        {
            ModelState.AddModelError("Default", _sharedLocalizer.Get("CodeCheckMaxCnt"));
            SetLockoutCountdown(user);
            return Page();
        }

        bool isValid;

        if (!string.IsNullOrEmpty(Code))
        {
            // ✅ TEST MODE (code from URL)
            isValid = TwoFactorCode == Code;
        }
        else
        {
            // ✅ REAL MODE
            isValid = await _userManager.VerifyTwoFactorTokenAsync(
                user,
                TokenOptions.DefaultEmailProvider,
                TwoFactorCode);
        }

        if (isValid)
        {
            await _signInManager.SignInAsync(user, isPersistent: false);

            // reset counters
            user.TwoFactorAttemptsCount = 0;
            user.TwoFactorVerifyFailedAttempts = 0;
            user.MessageAttemptsLockoutEnd = null;
            await _userManager.UpdateAsync(user);

            return string.IsNullOrEmpty(ReturnUrl) || ReturnUrl == "/"
                ? Redirect(_configuration["Urls:CustomerUrl"]!)
                : LocalRedirect(ReturnUrl);
        }

        user.TwoFactorVerifyFailedAttempts++;
        await _userManager.UpdateAsync(user);

        ModelState.AddModelError("Default", _sharedLocalizer.Get("InvalidAuthCode"));

        SetLockoutCountdown(user);
        return Page(); // ❗ stay on same page
    }

    public async Task<IActionResult> OnPostResendAsync()
    {
        if (string.IsNullOrEmpty(UserId))
            return RedirectToPage("./Login");

        var user = await _userManager.FindByIdAsync(UserId);

        if (user == null)
            return RedirectToPage("./Login");

        if (await HandleLockoutAsync(user))
            return Page();

        var now = _dateTime.Now;

        // ⛔ cooldown check
        if (user.CodeLockoutEndTime.HasValue && user.CodeLockoutEndTime > now)
        {
            var remaining = user.CodeLockoutEndTime.Value - now;

            ModelState.AddModelError("Default",
                _sharedLocalizer.Get("ResendCooldownMessage",
                    remaining.Minutes,
                    remaining.Seconds));

            SetLockoutCountdown(user);
            return Page(); // ❗ no redirect
        }

        var code = await SendTwoFactorCodeAsync(user, now);

        if (code == null)
        {
            SetLockoutCountdown(user);
            return Page();
        }

        TempData["SentCode"] = code;
        TempData["CodeSent"] = true;

        return RedirectToPage(new
        {
            userId = UserId,
            returnUrl = ReturnUrl
        });
    }

    // Helpers
    private async Task<bool> HandleLockoutAsync(User user)
    {
        if (await _userManager.IsLockedOutAsync(user))
        {
            ModelState.AddModelError("Default", _sharedLocalizer.Get("AccountLockout"));
            return true;
        }

        if (user.MessageAttemptsLockoutEnd.HasValue && user.MessageAttemptsLockoutEnd.Value > _dateTime.Now)
        {
            ModelState.AddModelError("Default", _sharedLocalizer.Get("ExceededMessageAttempts"));
            return true;
        }

        return false;
    }

    private async Task<string?> SendCodeIfNeededAsync(User user)
    {
        var now = _dateTime.Now;

        if (user.CodeLockoutEndTime == null || user.CodeLockoutEndTime <= now)
        {
            return await SendTwoFactorCodeAsync(user, now);
        }

        return await _userManager.GenerateTwoFactorTokenAsync(user, TokenOptions.DefaultEmailProvider);
    }

    private async Task<string?> SendTwoFactorCodeAsync(User user, DateTime now)
    {
        var maxAttempts = _verificationCodeSetting.TwoFactorAttemptsMaxCnt;
        if (user.TwoFactorAttemptsCount >= maxAttempts)
        {
            _logger.LogWarning("User {UserId} exceeded 2FA request limit.", user.Id);
            user.MessageAttemptsLockoutEnd = _dateTime.Now.AddDays(7);
            await _userManager.UpdateAsync(user);
            ModelState.AddModelError("Default", _sharedLocalizer.Get("ExceededMessageAttempts"));
            return null;
        }

        await _userManager.UpdateSecurityStampAsync(user);

        var code = await _userManager.GenerateTwoFactorTokenAsync(user, TokenOptions.DefaultEmailProvider);
        var (subject, plainText, htmlText) = TwoFactorEmailTemplate.Get(user.PreferredLanguage, code);

        var sent = await _emailSenderService.SendEmailAsync(
            user.Email!,
            subject,
            plainText,
            htmlText
        );

        if (sent)
        {
            TempData["CodeSent"] = true;
            user.TwoFactorAttemptsCount++;
            user.TwoFactorVerifyFailedAttempts = 0;
            user.CodeLockoutEndTime = now.AddMinutes(TwoFactorCodeSendLimitMinutes);
            await _userManager.UpdateAsync(user);
            _logger.LogInformation("2FA code sent. Count: {Count}", user.TwoFactorAttemptsCount);
            return code;
        }
        else
        {
            _logger.LogWarning("Failed to send 2FA code.");
            return null;
        }
    }

    private void SetLockoutCountdown(User user)
    {
        var now = _dateTime.Now;
        var lockoutTime = user.CodeLockoutEndTime ?? now;
        LockSmsTillSeconds = Math.Max(0, (int)(lockoutTime - now).TotalSeconds);
    }

    private Task<IActionResult> ReloadPageAsync() => OnGetAsync(ReturnUrl);
}
