using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.WebIdentity._Common.Models;
using System.Text.RegularExpressions;
using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.WebIdentity.Identity.Auth;
using ArtsakhApp.WebIdentity.Identity.Auth.Models.Commands;
using ArtsakhApp.WebIdentity.Resources;
using ArtsakhApp.WebIdentity.Services;

namespace ArtsakhApp.WebIdentity.Areas.Identity.Pages.Account
{
    public class ResetForgottenPassword : PageModel
    {
        private readonly ILogger<LoginModel> _logger;
        private readonly IAuthService _authService;
        private readonly SharedResourceService _localizer;
        public ResetForgottenPassword(ILogger<LoginModel> logger, IAuthService authService, SharedResourceService localizer)
        {
            _logger = logger;
            _authService = authService;
            _localizer = localizer;
        }

        [BindProperty] public InputModel Input { get; set; }
        [BindProperty] public PasswordOptionsResponse PasswordOptions { get; set; }

        [BindProperty(SupportsGet = true)] public string Username { get; set; } = string.Empty;

        public class InputModel
        {
            [Required(ErrorMessageResourceType = typeof(SharedResource),
                ErrorMessageResourceName = ValidationMessage.Required)]
            public string SmsCode { get; set; }

            [Required(ErrorMessageResourceType = typeof(SharedResource),
                ErrorMessageResourceName = ValidationMessage.Required)]
            [DataType(DataType.Password)]
            public string NewPassword { get; set; }

            [Required(ErrorMessageResourceType = typeof(SharedResource),
                ErrorMessageResourceName = ValidationMessage.Required)]
            [DataType(DataType.Password)]
            public string ConfirmPassword { get; set; }
        }

        public void OnGet()
        {
        }

        public async Task<IActionResult> OnPostAsync(string returnUrl, CancellationToken cancellationToken)
        {
            var command = new ChangeForgottenPasswordCommand
            {
                Username = Username,
                SmsCode = Input.SmsCode,
                NewPassword = Input.NewPassword,
                ConfirmPassword = Input.ConfirmPassword
            };

            if (!IsStrongPassword(command.NewPassword))
            {
                ModelState.AddModelError("Command.NewPassword", 
                    _localizer.Get("PasswordWeakStrength"));
                return Page();
            }

            try
            {
                await _authService.ChangeForgottenPasswordAsync(command, cancellationToken);

                return RedirectToPage("./Login");
            }
            catch (RestApiResponseException ex)
            {
                ModelState.AddModelError("error", ex.Message);
                return Page();
            }
            catch (Exception e)
            {
                _logger.LogError(e, e.Message);

            }

            return Page();
        }

        private bool IsStrongPassword(string password)
        {
            string pattern = $@"^(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z0-9]).{{{PasswordOptions.MinLength},}}$";
            return Regex.IsMatch(password ?? string.Empty, pattern);
        }
    }
}
