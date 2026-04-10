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
    public string ReturnUrl { get; set; }

    public async Task<IActionResult> OnGetAsync(string? returnUrl = null)
    {
        ReturnUrl = returnUrl!;

        var user = await _signInManager.GetTwoFactorAuthenticationUserAsync();

        if (user == null)
        {
            return RedirectToPage("./Login");
        }

        if (await HandleLockoutAsync(user)) return Page();

        if (TempData["CodeSent"] == null)
        {
            var code = await SendCodeIfNeededAsync(user);
            if (code == null)
            {
                return Page();
            }

            return RedirectToPage(new { code, returnUrl });
        }

        SetLockoutCountdown(user);
        TempData.Keep("CodeSent");

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        ReturnUrl = returnUrl!;

        if (!ModelState.IsValid)
            return await ReloadPageAsync();

        var user = await _signInManager.GetTwoFactorAuthenticationUserAsync();

        if (user == null)
        {
            return RedirectToPage("./Login");
        }

        var result = await _signInManager.TwoFactorSignInAsync(
            TokenOptions.DefaultEmailProvider,
            TwoFactorCode,
            isPersistent: false,
            rememberClient: false);

        if (result.Succeeded)
        {
            user!.TwoFactorAttemptsCount = 0;
            user!.MessageAttemptsLockoutEnd = null;
            await _userManager.UpdateAsync(user);

            _logger.LogInformation("User logged in with 2FA.");
            return !string.IsNullOrEmpty(ReturnUrl) && ReturnUrl != "/"
                ? LocalRedirect(ReturnUrl)
                : Redirect(_configuration["Urls:CustomerUrl"]!);
        }

        ModelState.AddModelError("Default", result.IsLockedOut
            ? _sharedLocalizer.Get("AccountLockout")
            : _sharedLocalizer.Get("InvalidAuthCode"));

        return await ReloadPageAsync();
    }

    public async Task<IActionResult> OnPostResendAsync()
    {
        var user = await _signInManager.GetTwoFactorAuthenticationUserAsync();

        if (user == null)
        {
            return RedirectToPage("./Login");
        }

        if (await HandleLockoutAsync(user)) return Page();

        var now = _dateTime.Now;

        if (user.CodeLockoutEndTime > now)
        {
            var remaining = user.CodeLockoutEndTime.Value - now;
            ModelState.AddModelError("Default",
                _sharedLocalizer.Get("ResendCooldownMessage",
                    remaining.Minutes,
                    remaining.Seconds));

            SetLockoutCountdown(user);
            return Page();
        }

        var code = await SendTwoFactorCodeAsync(user, now);

        if (code == null)
        {
            SetLockoutCountdown(user);
            return Page();
        }

        SetLockoutCountdown(user);
        TempData.Keep("CodeSent");

        return RedirectToPage(new { code, returnUrl = ReturnUrl });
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

        return string.Empty;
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
