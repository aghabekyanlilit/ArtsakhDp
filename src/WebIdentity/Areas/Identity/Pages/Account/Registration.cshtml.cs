using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Domain.Enums;
using ArtsakhApp.WebIdentity._Common.Models;
using ArtsakhApp.WebIdentity.Identity.Registration;
using ArtsakhApp.WebIdentity.Identity.Registration.Models.Commands;
using ArtsakhApp.WebIdentity.Resources;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ArtsakhApp.WebIdentity.Areas.Identity.Pages.Account;

public class RegistrationModel
{
    public string Language { set; get; }

    [Required(ErrorMessageResourceType = typeof(SharedResource),
        ErrorMessageResourceName = ValidationMessage.Required)]    
    /*[RegularExpression(@"^[Ա-Ֆա-ֆև \-]*$", ErrorMessage = ValidationMessage.ArmLetters)]*/
    public string Firstname { set; get; }

    [Required(ErrorMessageResourceType = typeof(SharedResource),
        ErrorMessageResourceName = ValidationMessage.Required)]    
    /*[RegularExpression(@"^[Ա-Ֆա-ֆև \-]*$", ErrorMessage = ValidationMessage.ArmLetters)]*/
    public string Lastname { set; get; }

    [Required(ErrorMessageResourceType = typeof(SharedResource),
        ErrorMessageResourceName = ValidationMessage.Required)]    
    /*[RegularExpression(@"^[Ա-Ֆա-ֆև \-]*$", ErrorMessage = ValidationMessage.ArmLetters)]*/
    public string Patronymic { set; get; }

    [Required(ErrorMessageResourceType = typeof(SharedResource),
        ErrorMessageResourceName = ValidationMessage.Required)]
    public string Birthdate { set; get; }

    public Boolean IsArmenianCitizen { set; get; }

    [Required(ErrorMessageResourceType = typeof(SharedResource),
        ErrorMessageResourceName = ValidationMessage.Required)]
    public Boolean HasAcceptedTerms { set; get; }

    [Required(ErrorMessageResourceType = typeof(SharedResource),
        ErrorMessageResourceName = ValidationMessage.Required)]
    [RegularExpression(@"^\d{10}$", 
        ErrorMessageResourceType = typeof(SharedResource),
        ErrorMessageResourceName = ValidationMessage.InvalidSocialCardFormat)]
    public string SocialCard { set; get; }

    [Required]
    public string CountryCode { get; set; }

    [Required(ErrorMessageResourceType = typeof(SharedResource),
        ErrorMessageResourceName = ValidationMessage.Required)]
    /*[RegularExpression(@"^\d+$", ErrorMessage = ValidationMessage.InvalidPhoneFormat)]*/
    public string Phone { set; get; }

    [Required(ErrorMessageResourceType = typeof(SharedResource),
        ErrorMessageResourceName = ValidationMessage.Required)]
    [EmailAddress(ErrorMessageResourceType = typeof(SharedResource),
        ErrorMessageResourceName = ValidationMessage.InvalidEmailFormat)]
    [RegularExpression(@"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$",
        ErrorMessageResourceType = typeof(SharedResource),
        ErrorMessageResourceName = ValidationMessage.InvalidEmailFormat)]
    public string Email { set; get; }

    [Required(ErrorMessageResourceType = typeof(SharedResource),
        ErrorMessageResourceName = ValidationMessage.Required)]
    public string Password { set; get; }

    [Required(ErrorMessageResourceType = typeof(SharedResource),
        ErrorMessageResourceName = ValidationMessage.Required)]
    [Compare("Password",
    ErrorMessageResourceType = typeof(SharedResource),
    ErrorMessageResourceName = ValidationMessage.InvalidPasswordConfirm)]
    public string ConfirmPassword { set; get; }

    [Required(ErrorMessageResourceType = typeof(SharedResource),
        ErrorMessageResourceName = ValidationMessage.Required)]
    public string RecaptchaToken { set; get; }
}

public class Registration : PageModel
{
    private readonly IConfiguration _configuration;
    private readonly IRegistrationService _registrationService;
    private readonly IApplicationDbContext _context;
    public Registration(IConfiguration configuration, 
        IRegistrationService registrationService, 
        IApplicationDbContext context)
    {
        _configuration = configuration;
        _registrationService = registrationService;
        _context = context;
    }

    public void OnGet()
    {
    }

    [BindProperty] public RegistrationModel RegistrationModel { get; set; }
    [BindProperty] public PasswordOptionsResponse PasswordOptions { get; set; }

    public List<SelectListItem> Languages { get; } = new List<SelectListItem>
    {
        new SelectListItem("Russian", "ru"),
        new SelectListItem("Armenian", "hy"),
        new SelectListItem("English", "en"),
    };

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken = default)
    {
        await Task.Delay(1000);

        //var emailExists = await _context.Users.AnyAsync(u => u.Email == RegistrationModel.Email, cancellationToken);
        //if (emailExists)
        //{
        //    //ModelState.AddModelError(nameof(RegistrationModel.Email), Localizer.Get("EmailAlreadyExists"));
        //}

        //var phoneExists = await _context.Users.AnyAsync(
        //    u => u.PhoneNumber == RegistrationModel.Phone && u.CountryCode == RegistrationModel.CountryCode,
        //    cancellationToken);
        //if (phoneExists)
        //{
        //    //ModelState.AddModelError(nameof(RegistrationModel.Phone), Localizer.Get("PhoneAlreadyExists"));
        //}

        //if (!ModelState.IsValid)
        //{
        //    return Page();
        //}

        var registrationRequest = new RegistrationCommand
        {
            Firstname = RegistrationModel.Firstname,
            Lastname = RegistrationModel.Lastname,
            Middlename = RegistrationModel.Patronymic,
            SocialCard = RegistrationModel.SocialCard,
            Birthdate = RegistrationModel.Birthdate,
            Language = Enum.Parse<Language>(RegistrationModel.Language, ignoreCase: true),
            Email = RegistrationModel.Email,
            Password = RegistrationModel.Password,
            CountryCode = RegistrationModel.CountryCode,
            PhoneNumber = RegistrationModel.Phone
        };

        try
        {
            var userId = await _registrationService.RegisterAsync(registrationRequest, cancellationToken);
            TempData["TempUserId"] = userId.ToString();

            return RedirectToPage($"./PhoneVerification");
        }
        catch (Exception ex)
        {
            ViewData["ErrorMessage"] = ex.Message;
            return Page();
        }
    }

    private bool IsStrongPassword(string password)
    {
        string pattern = $@"^(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z0-9]).{{{PasswordOptions.MinLength},}}$";
        return Regex.IsMatch(password ?? string.Empty, pattern);
    }
}
