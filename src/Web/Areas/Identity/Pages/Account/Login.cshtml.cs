using System;
using System.ComponentModel.DataAnnotations;
using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application._Settings;
using ArtsakhApp.Application._Settings.Models;
using ArtsakhApp.Application.EmailSender;
using ArtsakhApp.Application.TimeProvider;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Web.Resources;
using ArtsakhApp.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ArtsakhApp.Web.Areas.Identity.Pages.Account
{
    public class LoginModel : PageModel
    {
        private readonly SignInManager<User> _signInManager;
        private readonly UserManager<User> _userManager;
        private readonly IConfiguration _configuration;
        private readonly ILogger<LoginModel> _logger;
        private readonly SharedResourceService _sharedLocalizer;
        private readonly EmployeeAccessSettings _employeeAccessSettings;

        public LoginModel(SignInManager<User> signInManager,
            ILogger<LoginModel> logger, UserManager<User> userManager, IConfiguration configuration,
            IDateTime dateTime, IEmailSenderService emailSenderService, SharedResourceService sharedLocalizer,
            IApplicationSettings settings)
        {
            _signInManager = signInManager;
            _logger = logger;
            _userManager = userManager;
            _configuration = configuration;
            _sharedLocalizer = sharedLocalizer;
            _employeeAccessSettings = settings.EmployeeAccessSettings;
        }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        [BindProperty]
        public InputModel Input { get; set; }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        public IList<AuthenticationScheme> ExternalLogins { get; set; }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        public string ReturnUrl { get; set; }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        [TempData]
        public string ErrorMessage { get; set; }

        [TempData]
        public string SuccessMessage { get; set; }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        public class InputModel
        {
            [Required(ErrorMessageResourceType = typeof(SharedResource),
                ErrorMessageResourceName = ValidationMessage.Required)]
            public string Username { get; set; }

            [Required(ErrorMessageResourceType = typeof(SharedResource),
                ErrorMessageResourceName = ValidationMessage.Required)]
            [DataType(DataType.Password)]
            public string Password { get; set; }

            [Display(Name = "Remember me?")] public bool RememberMe { get; set; }
        }

        public async Task<IActionResult> OnGetAsync(string? returnUrl = null)
        {
            TempData.Remove("ResendTime");
            TempData.Remove("SubscriberId");
            TempData.Remove("CodeSent");

            if (User?.Identity?.IsAuthenticated == true)
            {
                var defaultUrl = _configuration["Urls:CustomerUrl"] ?? "/";

                if (!string.IsNullOrWhiteSpace(returnUrl))
                {
                    if (Uri.TryCreate(returnUrl, UriKind.Absolute, out var parsedUrl))
                    {
                        return Redirect(returnUrl);
                    }
                    else
                    {
                        return LocalRedirect(returnUrl);
                    }
                }

                return Redirect(defaultUrl);
            }

            if (!string.IsNullOrEmpty(ErrorMessage))
            {
                ModelState.AddModelError("Input.Password", ErrorMessage);
            }

            returnUrl ??= Url.Content("~/");

            // Clear the existing external cookie to ensure a clean login process
            await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);

            ExternalLogins = (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();

            ReturnUrl = returnUrl;
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
        {
            returnUrl ??= Url.Content("~/");

            ExternalLogins = (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();

            if (!ModelState.IsValid)
            {
                return Page();
            }

            var user = await _userManager.Users
                .Include(u => u.EmployeeProfile)
                .FirstOrDefaultAsync(u => u.UserName == Input.Username);

            if (user == null)
            {
                ModelState.AddModelError("Input.Password", _sharedLocalizer.Get(ValidationMessage.InvalidCredentials));
                return Page();
            }

            //var passwordValid = await _userManager.CheckPasswordAsync(user, Input.Password);
            //if (!passwordValid)
            //{
            //    ModelState.AddModelError("Input.Password", _sharedLocalizer.Get(ValidationMessage.InvalidCredentials));
            //    return Page();
            //}



            var remoteIp = HttpContext.Connection.RemoteIpAddress?.ToString();

            if (!_employeeAccessSettings.TestMode && user.EmployeeProfile != null)
            {
                if (string.IsNullOrEmpty(remoteIp) || !_employeeAccessSettings.AllowedIps.Contains(remoteIp))
                {
                    ModelState.AddModelError("Input.Password", _sharedLocalizer.Get("AccessFromThisIpIsNotAllowed"));
                    return Page();
                }
            }

            if (_userManager.SupportsUserPhoneNumber && !await _userManager.IsPhoneNumberConfirmedAsync(user))
            {
                TempData.Remove("ResendTime");
                TempData.Remove("SubscriberId");
                TempData["TempUserId"] = user.Id;
                return RedirectToPage($"./PhoneVerification");
            }

            if (_userManager.SupportsUserEmail && !await _userManager.IsEmailConfirmedAsync(user))
            {
                TempData.Remove("ResendTime");
                TempData.Remove("SubscriberId");
                TempData["TempUserId"] = user.Id;
                return RedirectToPage("./EmailVerification");
            }

            var result = await _signInManager.PasswordSignInAsync(Input.Username, Input.Password, Input.RememberMe,
                lockoutOnFailure: true);

            if (result.Succeeded)
            {
                _logger.LogInformation("User logged in.");

                if (string.IsNullOrWhiteSpace(returnUrl) || returnUrl == "/")
                {
                    return Redirect(_configuration["Urls:CustomerUrl"]!);
                }

                if (Uri.TryCreate(returnUrl, UriKind.Absolute, out var parsedUrl))
                {
                    return Redirect(returnUrl);
                }

                return LocalRedirect(returnUrl);
            }

            if (result.RequiresTwoFactor)
            {
                //if (user.CodeLockoutEndTime > _dateTime.Now)
                //{
                //    return RedirectToPage($"./LoginWith2fa", new { ReturnUrl = returnUrl });
                //}

                ////await _signInManager.SignInAsync(user, isPersistent: false, authenticationMethod: "TwoFactorUserId");
                //var smsCode = await _userManager.GenerateTwoFactorTokenAsync(user, TokenOptions.DefaultEmailProvider);

                //var (subject, plainText, htmlText) = TwoFactorEmailTemplate.Get(user.PreferredLanguage, smsCode);

                //await _emailSenderService.SendEmailAsync(
                //    user.Email!,
                //    subject,
                //    plainText,
                //    htmlText
                //);

                //user.CodeLockoutEndTime = _dateTime.Now.AddMinutes(TwoFactorCodeSendLimitMinutes);
                //await _userManager.UpdateAsync(user);

                TempData.Remove("CodeSent");
                return RedirectToPage($"./LoginWith2fa", new { ReturnUrl = returnUrl });
            }

            if (result.IsLockedOut)
            {
                var isPasswordValid = await _userManager.CheckPasswordAsync(user, Input.Password);
                if (isPasswordValid)
                {
                    _logger.LogWarning("User account locked out.");
                    ModelState.AddModelError("Input.Password",
                        _sharedLocalizer.Get(ValidationMessage.AccountLockout));
                    return Page();
                }

                ModelState.AddModelError("Input.Password",
                    _sharedLocalizer.Get(ValidationMessage.InvalidCredentials));
                return Page();
            }

            ModelState.AddModelError("Input.Password", _sharedLocalizer.Get(ValidationMessage.InvalidCredentials));
            return Page();

            // If we got this far, something failed, redisplay form
        } 
    }
}
