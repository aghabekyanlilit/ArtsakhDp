using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.People.Models.Commands.Shared;
using ArtsakhApp.Domain.Enums;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Identity.Registration;
using ArtsakhApp.Application.Identity.Registration.Models.Commands;
using ArtsakhApp.Web.Resources;
using ArtsakhApp.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ArtsakhApp.Web.Areas.Identity.Pages.Account;

public class RegistrationModel
{
    public string Language { set; get; }

    [Required(ErrorMessageResourceType = typeof(SharedResource),
        ErrorMessageResourceName = ValidationMessage.Required)]
    [MaxLength(50, ErrorMessageResourceType = typeof(SharedResource),
        ErrorMessageResourceName = ValidationMessage.MaxLength50)]
    /*[RegularExpression(@"^[Ա-Ֆա-ֆև \-]*$", ErrorMessage = ValidationMessage.ArmLetters)]*/
    public string FirstName { set; get; }

    [Required(ErrorMessageResourceType = typeof(SharedResource),
        ErrorMessageResourceName = ValidationMessage.Required)]
    [MaxLength(50, ErrorMessageResourceType = typeof(SharedResource),
        ErrorMessageResourceName = ValidationMessage.MaxLength50)]
    /*[RegularExpression(@"^[Ա-Ֆա-ֆև \-]*$", ErrorMessage = ValidationMessage.ArmLetters)]*/
    public string LastName { set; get; }

    [Required(ErrorMessageResourceType = typeof(SharedResource),
        ErrorMessageResourceName = ValidationMessage.Required)]
    [MaxLength(50, ErrorMessageResourceType = typeof(SharedResource),
        ErrorMessageResourceName = ValidationMessage.MaxLength50)]
    /*[RegularExpression(@"^[Ա-Ֆա-ֆև \-]*$", ErrorMessage = ValidationMessage.ArmLetters)]*/
    public string MiddleName { set; get; }

    [Required(ErrorMessageResourceType = typeof(SharedResource),
        ErrorMessageResourceName = ValidationMessage.Required)]
    public string Birthdate { set; get; }

    //[Range(typeof(bool), "true", "true",
    //    ErrorMessageResourceType = typeof(SharedResource),
    //    ErrorMessageResourceName = ValidationMessage.Required)]
    public bool HasAcceptedTerms { set; get; }

    public bool IsLocalCitizen { get; set; }

    [Required(ErrorMessageResourceType = typeof(SharedResource),
        ErrorMessageResourceName = ValidationMessage.Required)]
    [RegularExpression(@"^\d{10}$",
        ErrorMessageResourceType = typeof(SharedResource),
        ErrorMessageResourceName = ValidationMessage.InvalidSocialCardFormat)]
    public string SocialCard { set; get; }

    [Required] public string CountryCode { get; set; }

    private string? _phoneNumber;

    [Required(ErrorMessageResourceType = typeof(SharedResource),
        ErrorMessageResourceName = ValidationMessage.Required)]
    [RegularExpression(@"^[0-9\-]+$", ErrorMessageResourceType = typeof(SharedResource), ErrorMessageResourceName = ValidationMessage.InvalidPhoneFormat)]
    public string PhoneNumber 
    { 
        get => _phoneNumber!; 
        set => _phoneNumber = value?.Trim(); 
    }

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
    [RegularExpression(ValidationPattern.Password,
        ErrorMessageResourceType = typeof(SharedResource),
        ErrorMessageResourceName = ValidationMessage.InvalidPasswordFormat)]
    public string Password { set; get; }

    [Required(ErrorMessageResourceType = typeof(SharedResource),
        ErrorMessageResourceName = ValidationMessage.Required)]
    [Compare("Password",
        ErrorMessageResourceType = typeof(SharedResource),
        ErrorMessageResourceName = ValidationMessage.InvalidPasswordConfirm)]
    public string ConfirmPassword { set; get; }

    //[Required(ErrorMessageResourceType = typeof(SharedResource),
    //    ErrorMessageResourceName = ValidationMessage.Required)]
    public string? RecaptchaToken { set; get; }
}

public class Registration : PageModel
{
    private readonly IConfiguration _configuration;
    private readonly IRegistrationService _registrationService;
    private readonly IApplicationDbContext _context;
    private readonly SharedResourceService _sharedLocalizer;


    public Registration(IConfiguration configuration,
        IRegistrationService registrationService,
        IApplicationDbContext context,
        SharedResourceService sharedLocalizer)
    {
        _configuration = configuration;
        _registrationService = registrationService;
        _context = context;
        _sharedLocalizer = sharedLocalizer;
    }

    public void OnGet()
    {
        if (User?.Identity?.IsAuthenticated == true)
        {
            Response.Redirect(_configuration["Urls:CustomerUrl"] ?? "/");
            return;
        }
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

        if (!RegistrationModel.HasAcceptedTerms)
        {
            ModelState.AddModelError("RegistrationModel.HasAcceptedTerms", _sharedLocalizer.Get(ValidationMessage.Required));
        }

        if (!RegistrationModel.IsLocalCitizen)
        {
            RegistrationModel.SocialCard = string.Empty;

            ModelState.Remove("RegistrationModel.SocialCard");
        }

        if (!AgeHelper.IsAtLeastAge(RegistrationModel.Birthdate))
        {
            ModelState.AddModelError("RegistrationModel.Birthdate", _sharedLocalizer.Get("MinimumAge10"));
        }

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

        // Custom server-side validation based on language
        var language = Enum.Parse<Language>(RegistrationModel.Language, ignoreCase: true);
        ValidateLanguageField(RegistrationModel.FirstName, "FirstName", _sharedLocalizer.Get("FirstName"), language);
        ValidateLanguageField(RegistrationModel.LastName, "LastName",  _sharedLocalizer.Get("LastName"), language);
        ValidateLanguageField(RegistrationModel.MiddleName, "MiddleName",  _sharedLocalizer.Get("MiddleName"), language);

        //// If any model error exists, return early
        if (ModelState.GetValidationState("RegistrationModel.FirstName") != ModelValidationState.Valid
            || ModelState.GetValidationState("RegistrationModel.LastName") != ModelValidationState.Valid
            || ModelState.GetValidationState("RegistrationModel.MiddleName") != ModelValidationState.Valid)
        {
            return Page();
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        if (!PhoneValidationHelper.BeValidPhone(RegistrationModel.CountryCode, RegistrationModel.PhoneNumber))
        {
            ModelState.AddModelError("RegistrationModel.PhoneNumber", _sharedLocalizer.Get(ValidationMessage.PhoneDoesNotMatchCountryCode));
            return Page();
        }

        var verifiedPerson = await _context.People
            .AsNoTracking()
            .Include(p => p.PersonTranslations)
            .FirstOrDefaultAsync(p =>
                p.SocialCard == RegistrationModel.SocialCard &&
                p.VerificationStatus == VerificationStatus.Approved,
                cancellationToken);

        if (verifiedPerson != null)
        {
            var personTranslation = verifiedPerson.PersonTranslations
                .FirstOrDefault(t => t.Language == RegistrationModel.Language);

            ViewData["IsDataVerified"] = true;

            if (personTranslation == null)
            {
                ViewData["IsFullReadonly"] = false;
            }
            else
            {
                bool isModified = !string.Equals(personTranslation.FirstName, RegistrationModel.FirstName?.Trim(), StringComparison.OrdinalIgnoreCase)
                    || !string.Equals(personTranslation.LastName, RegistrationModel.LastName?.Trim(), StringComparison.OrdinalIgnoreCase)
                    || !string.Equals(personTranslation.MiddleName, RegistrationModel.MiddleName?.Trim(), StringComparison.OrdinalIgnoreCase)
                    || verifiedPerson.Birthdate.ToString("yyyy-MM-dd") != RegistrationModel.Birthdate;

                if (isModified)
                {
                    RegistrationModel.FirstName = personTranslation.FirstName;
                    RegistrationModel.LastName = personTranslation.LastName;
                    RegistrationModel.MiddleName = personTranslation.MiddleName;
                    RegistrationModel.Birthdate = verifiedPerson.Birthdate.ToString("yyyy-MM-dd");

                    ViewData["IsFullReadonly"] = true;

                    ModelState.Clear();
                    ModelState.AddModelError(string.Empty, _sharedLocalizer.Get("VerifiedPersonFound"));

                    return Page();
                }

                ViewData["IsFullReadonly"] = true;
            }
        }

        var registrationRequest = new RegistrationCommand
        {
            Name = new PersonNameInfo
            {
                Language = language,
                FirstName = RegistrationModel.FirstName!,
                LastName = RegistrationModel.LastName!,
                MiddleName = RegistrationModel.MiddleName!
            },
            IsLocalCitizen = RegistrationModel.IsLocalCitizen,
            SocialCard = RegistrationModel.SocialCard,
            Birthdate = RegistrationModel.Birthdate,
            Email = RegistrationModel.Email,
            Password = RegistrationModel.Password,
            CountryCode = RegistrationModel.CountryCode,
            PhoneNumber = RegistrationModel.PhoneNumber,
            HasAcceptedTerms = RegistrationModel.HasAcceptedTerms
        };
        try
        {
            var userId = await _registrationService.RegisterAsync(registrationRequest, cancellationToken);
            TempData.Remove("ResendTime");
            TempData.Remove("SubscriberId");
            TempData["TempUserId"] = userId.ToString();

            return RedirectToPage($"./PhoneVerification");
        }
        catch (InvalidOperationException ex)
        {
            var errorCodes = ex.Message.Split(',', StringSplitOptions.RemoveEmptyEntries);

            var localizedMessages = errorCodes
                .Select(code => _sharedLocalizer.Get(code.Trim()))
                .Where(msg => !string.IsNullOrWhiteSpace(msg));

            ViewData["ErrorMessage"] = string.Join("\n", localizedMessages);
            
            return Page();
        }
        catch (Exception)
        {
            ViewData["ErrorMessage"] = _sharedLocalizer.Get("UnknownError");
            return Page();
        }
    }

    private bool IsStrongPassword(string password)
    {
        string pattern = $@"^(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z0-9]).{{{PasswordOptions.MinLength},}}$";
        return Regex.IsMatch(password ?? string.Empty, pattern);
    }
    
    private void ValidateLanguageField(string fieldValue, string fieldName, string displayName, Language language)
    {
        string? pattern = language switch
        {
            Language.Hy => @"^[Ա-Ֆա-ֆև \-]*$",
            Language.Ru => @"^[А-Яа-яЁё \-]*$",
            Language.En => @"^[A-Za-z \-]*$",
            _ => null
        };

        if (string.IsNullOrWhiteSpace(fieldValue) || string.IsNullOrWhiteSpace(pattern))
            return;

        if (!Regex.IsMatch(fieldValue, pattern))
        {
            var errorMessage = language switch
            {
                Language.Hy => _sharedLocalizer.Get("AcceptedLanguageHy"),
                Language.Ru => _sharedLocalizer.Get("AcceptedLanguageRu"),
                Language.En => _sharedLocalizer.Get("AcceptedLanguageEn"),
                _ => _sharedLocalizer.Get("invalidField")
            };

            ModelState.AddModelError($"RegistrationModel.{fieldName}", errorMessage);
        }
    }
}
