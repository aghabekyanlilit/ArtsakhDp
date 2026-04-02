using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application.TimeProvider;
using ArtsakhApp.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using ArtsakhApp.Application.SmsSender;
using ArtsakhApp.Web.Services;
using ArtsakhApp.Web.Resources;

namespace ArtsakhApp.Web.Areas.Identity.Pages.Account;

public class ForgotPassword(SignInManager<User> signInManager, 
    UserManager<User> userManager, 
    IConfiguration configuration, 
    ISmsSenderService smsSender, 
    IDateTime dateTime, 
    SharedResourceService sharedLocalizer) : PageModel
{

    private readonly SignInManager<User> _signInManager = signInManager;
    private readonly UserManager<User> _userManager = userManager;
    private readonly IConfiguration _configuration = configuration;
    private readonly ISmsSenderService _smsSender = smsSender;
    private readonly IDateTime _dateTime = dateTime;
    private readonly SharedResourceService _sharedLocalizer = sharedLocalizer;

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
    [TempData]
    public string ErrorMessage { get; set; }

    [BindProperty] public bool IsReset { get; set; }

    [BindProperty(SupportsGet = true)] public string? ReturnUrl { get; set; }

    /// <summary>
    ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
    ///     directly from your code. This API may change or be removed in future releases.
    /// </summary>
    public class InputModel
    {
        [Required(ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = ValidationMessage.Required)]
        public string Username { get; set; }
    }

    public void OnGetAsync()
    {
        if (!string.IsNullOrEmpty(ErrorMessage))
        {
            ModelState.AddModelError(string.Empty, ErrorMessage);
        }
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var user = await _userManager.FindByNameAsync(Input.Username);
        if (user == null)
        {
            ModelState.AddModelError("Input.Username", _sharedLocalizer.Get(Application._Common.Constants.ErrorMessage.PhoneNumberDoesntExist));
            return Page();
        }

        if (user.DisableDate != null || await _userManager.IsLockedOutAsync(user))
        {
            ModelState.AddModelError("Input.Username",
                _sharedLocalizer.Get(ValidationMessage.AccountLockout));
            return Page();
        }
        //var result = await mediator.Send(new RequestPasswordResetCommand(Input.Username), cancellationToken);
        //await _signInManager.SignInAsync(user, isPersistent: false, authenticationMethod: "ResetPassword");

        await _userManager.UpdateSecurityStampAsync(user);

        var smsCode = await _userManager.GenerateChangePhoneNumberTokenAsync(user, user.PhoneNumber!);

        var smsMessage = SmsMessageTemplate.Get(user.PreferredLanguage, smsCode);

        var result = await _smsSender.SendMessage(user.PhoneNumber!, smsMessage);

        if (!result.Success)
        {
            ModelState.AddModelError("Input.Username", _sharedLocalizer.Get(Application._Common.Constants.ErrorMessage.CannotSendCode));
            return Page();
        }

        user.CodeLockoutEndTime = _dateTime.Now.AddMinutes(2);
        await _userManager.UpdateAsync(user);

        return RedirectToPage($"./ResetForgottenPassword", new { Username = user.UserName, Code = smsCode, ReturnUrl = ReturnUrl });

    }
}
