using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ArtsakhApp.WebIdentity.Areas.Identity.Pages.Account;

public class PhoneVerification : PageModel
{
    public void OnGet()
    {
        
    }
    public async Task<IActionResult> OnPostAsync()
    {
        await Task.Delay(1000);

        try
        {
            return RedirectToPage($"./EmailVerification");
        }
        catch (Exception ex)
        {
            ViewData["ErrorMessage"] = ex.Message;
            return Page();
        }
    }
}
