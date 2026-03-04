using ArtsakhApp.Application.EmailSender;
using ArtsakhApp.Application.EmailTemplates;
using ArtsakhApp.Application.TimeProvider;
using ArtsakhApp.Domain.Entities;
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

    public int TwoFactorCodeSendLimitMinutes => 2;

    public LoginWith2fa(
        SignInManager<User> signInManager,
        IConfiguration configuration,
        ILogger<LoginWith2fa> logger,
        IDateTime dateTime,
        SharedResourceService sharedLocalizer,
        UserManager<User> userManager,
        IEmailSenderService emailSenderService
    )
    {
        _signInManager = signInManager;
        _configuration = configuration;
        _logger = logger;
        _dateTime = dateTime;
        _sharedLocalizer = sharedLocalizer;
        _userManager = userManager;
        _emailSenderService = emailSenderService;
    }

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
            await SendCodeIfNeededAsync(user);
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

        await SendTwoFactorCodeAsync(user, now);

        SetLockoutCountdown(user);
        TempData.Keep("CodeSent");

        return RedirectToPage();
    }

    // Helpers
    private async Task<bool> HandleLockoutAsync(User user)
    {
        if (await _userManager.IsLockedOutAsync(user))
        {
            ModelState.AddModelError("Default", _sharedLocalizer.Get("AccountLockout"));
            return true;
        }

        return false;
    }

    private async Task SendCodeIfNeededAsync(User user)
    {
        var now = _dateTime.Now;

        if (user.CodeLockoutEndTime == null || user.CodeLockoutEndTime <= now)
        {
            await SendTwoFactorCodeAsync(user, now);
        }
    }

    private async Task SendTwoFactorCodeAsync(User user, DateTime now)
    {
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
            user.CodeLockoutEndTime = now.AddMinutes(TwoFactorCodeSendLimitMinutes);
            await _userManager.UpdateAsync(user);
            _logger.LogInformation("2FA code sent.");
        }
        else
        {
            _logger.LogWarning("Failed to send 2FA code.");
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
