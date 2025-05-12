using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ArtsakhApp.WebIdentity.Areas.Identity.Pages.Account;

public class EmailVerification : PageModel
{
    public void OnGet()
    {
        
    }
    public async Task<IActionResult> OnPostAsync()
    {
        await Task.Delay(1000);

        try
        {
            return RedirectToPage($"./Login");
        }
        catch (Exception ex)
        {
            ViewData["ErrorMessage"] = ex.Message;
            return Page();
        }
    }
}
