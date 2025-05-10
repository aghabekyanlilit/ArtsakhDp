using ArtsakhApp.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ArtsakhApp.WebIdentity.Areas.Identity.Pages.Account;

public class LoginWith2fa : PageModel
{
    private readonly SignInManager<User> _signInManager;
    private readonly IConfiguration _configuration;
    private readonly ILogger<LoginWith2fa> _logger;
    
    public LoginWith2fa(SignInManager<User> signInManager, IConfiguration configuration, ILogger<LoginWith2fa> logger)
    {
        _signInManager = signInManager;
        _configuration = configuration;
        _logger = logger;
    }

    [BindProperty]
    public string TwoFactorCode { get; set; }
    public string ReturnUrl { get; set; }
    
    public void OnGet()
    {
        
    }

    public async Task<IActionResult> OnPost()
    {
        var user = await _signInManager.GetTwoFactorAuthenticationUserAsync();
        if (user == null)
        {
            throw new InvalidOperationException("Unable to load two-factor authentication user.");
        }

        // Sign in with the provided two-factor code.
        var result = await _signInManager.TwoFactorSignInAsync("Phone", TwoFactorCode, isPersistent: false, rememberClient: false);
    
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
            ModelState.AddModelError("Default", "User account locked out.");
            return Page();
        }

        ModelState.AddModelError("Default", "Invalid authentication code.");
        return Page();
    }
}
