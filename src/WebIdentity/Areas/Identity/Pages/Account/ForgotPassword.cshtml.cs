using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using ArtsakhBankLoans.Application._Common.Constants;


namespace ArtsakhApp.WebIdentity.Areas.Identity.Pages.Account;

public class ForgotPassword : PageModel
{
    public void OnGet()
    {
        
    }
    [BindProperty]
    public InputModel Input { get; set; }
    public class InputModel
    {
        [Required(ErrorMessage = ValidationMessage.Required)]
        public string Phone { get; set; }

    }
}
