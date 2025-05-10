using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ArtsakhApp.WebIdentity.Areas.Identity.Pages.Account;

public class ResetPassword : PageModel
{
    private readonly ILogger<LoginModel> _logger;

    public ResetPassword( ILogger<LoginModel> logger)
    {
        _logger = logger;
    }

    [BindProperty] public InputModel Input { get; set; }

    [BindProperty(SupportsGet = true)] public string Username { get; set; } = string.Empty;
    
    public class InputModel
    {
        [Required]
        [DataType(DataType.Password)]
        public string CurrentPassword { get; set; }
        
        [Required]
        [DataType(DataType.Password)]
        public string NewPassword { get; set; }

        [Required]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; }
    }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {

        await Task.Delay(1000);
        // var command = new ChangePasswordCommand()
        // {
        //     Username = Username,
        //     CurrentPassword = Input.CurrentPassword,
        //     NewPassword = Input.NewPassword,
        //     ConfirmPassword = Input.ConfirmPassword
        // };
        //
        // var validationResult = await _validator.ValidateAsync(command);

        // if (!validationResult.IsValid)
        // {
        //     foreach (var error in validationResult.Errors)
        //     {
        //         ModelState.AddModelError($"Command.{error.PropertyName}", error.ErrorMessage);
        //     }
        //
        //     return Page();
        // }
        //
        // try
        // {
        //     await _mediator.Send(command);
        //
        //     return RedirectToPage("./Login");
        // }
        // catch (RestApiResponseException ex)
        // {
        //     ModelState.AddModelError("error", ex.Message);
        //     return Page();
        // }
        // catch (Exception e)
        // {
        //    _logger.LogError(e, e.Message);
        //    
        // }
        
        return Page();
    }
}
