using ArtsakhApp.Application.TimeProvider;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.WebIdentity.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ArtsakhApp.WebIdentity.Areas.Identity.Pages.Account;

public class LoginWith2fa : PageModel
{
    private readonly SignInManager<User> _signInManager;
    private readonly IConfiguration _configuration;
    private readonly ILogger<LoginWith2fa> _logger;
    private readonly IDateTime _dateTime;
    private readonly SharedResourceService _sharedLocalizer;

    public LoginWith2fa(SignInManager<User> signInManager, IConfiguration configuration, ILogger<LoginWith2fa> logger,
        IDateTime dateTime, SharedResourceService sharedLocalizer)
    {
        _signInManager = signInManager;
        _configuration = configuration;
        _logger = logger;
        _dateTime = dateTime;
        _sharedLocalizer = sharedLocalizer;
    }

    [BindProperty] public string TwoFactorCode { get; set; }

    [BindProperty] public int LockSmsTillSeconds { get; set; }
    public string ReturnUrl { get; set; }

    public async Task OnGet()
    {
        var user = await _signInManager.GetTwoFactorAuthenticationUserAsync();
        var now = _dateTime.Now;
        var lockSmsTill = user?.CodeLockoutEndTime ?? now.AddMinutes(LoginModel.TwoFactorCodeSendLimitMinutes);
        LockSmsTillSeconds = (int)(lockSmsTill - now).TotalSeconds;
    }

    public async Task<IActionResult> OnPost()
    {
        var user = await _signInManager.GetTwoFactorAuthenticationUserAsync();
        if (user == null)
        {
            _logger.LogWarning("2FA user is null. Redirecting to login.");
            return RedirectToPage("./Login");
        }

        // Sign in with the provided two-factor code.
        var result = await _signInManager.TwoFactorSignInAsync("Email", TwoFactorCode, isPersistent: false, rememberClient: false);

        if (result.Succeeded)
        {
            _logger.LogInformation("User logged in.");
            return !string.IsNullOrWhiteSpace(ReturnUrl)
                ? LocalRedirect(ReturnUrl)
                : Redirect($"{_configuration["Urls:CustomerUrl"]!}");
        }

        if (result.IsLockedOut)
        {
            _logger.LogWarning("User account locked out.");
            ModelState.AddModelError("Default", _sharedLocalizer.Get("AccountLockout"));
            return Page();
        }

        ModelState.AddModelError("Default", _sharedLocalizer.Get("InvalidAuthCode"));
        return Page();
    }
}
