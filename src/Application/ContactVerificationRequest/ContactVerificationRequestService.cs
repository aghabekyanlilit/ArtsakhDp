using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.TimeProvider;
using ArtsakhApp.Application.VerificationCodes.Models.Responses;
using ArtsakhApp.Application.VerificationCodes;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;
using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Settings.Models;
using ArtsakhApp.Application._Settings;
using ArtsakhApp.Application.ContactVerificationRequest.Models.Commands;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.EmailSender;
using ArtsakhApp.Application.EmailTemplates;
using ArtsakhApp.Application.SmsSender;
using Microsoft.AspNetCore.Identity;

namespace ArtsakhApp.Application.ContactVerificationRequest;
public class ContactVerificationRequestService : IContactVerificationRequestService
{
    private readonly IApplicationDbContext _context;
    private readonly IVerificationCodeService _verificationCodeService;
    private readonly IDateTime _dateTime;
    private readonly ICurrentUserService _currentUserService;
    private readonly VerificationCodeSetting _verificationCodeSetting;
    private readonly UserManager<User> _userManager;
    private readonly IEmailSenderService _emailSenderService;
    private readonly ISmsSenderService _smsSenderService;

    public ContactVerificationRequestService(
        IApplicationDbContext context,
        IVerificationCodeService verificationCodeService,
        IDateTime dateTime,
        ICurrentUserService currentUserService,
        IApplicationSettings settings,
        UserManager<User> userManager,
        IEmailSenderService emailSenderService,
        ISmsSenderService smsSenderService)
    {
        _context = context;
        _verificationCodeService = verificationCodeService;
        _dateTime = dateTime;
        _currentUserService = currentUserService;
        _verificationCodeSetting = settings.VerificationCodeSetting;
        _userManager = userManager;
        _emailSenderService = emailSenderService;
        _smsSenderService = smsSenderService;
    }

    public async Task<Result<SmsResponse>> RequestPhoneChangeVerificationAsync(
        RequestPhoneChangeVerificationCommand request, 
        CancellationToken cancellationToken)
    {
        var userId = _currentUserService.Id;
        if (string.IsNullOrWhiteSpace(userId))
            throw new NotFoundException(nameof(User));

        var user = await _context.Users
            .SingleOrDefaultAsync(u => u.Id == userId, cancellationToken) ?? 
            throw new NotFoundException(nameof(User), userId);

        var newPhoneNumber = request.NewPhoneNumber.Trim().Replace(" ", "");
        var countryCode = request.CountryCode.Trim();

        if (user.PhoneNumber == newPhoneNumber && user.CountryCode == countryCode)
            return AppErrors.ContactChangeErrors.PhoneAlreadyCurrent;

        bool phoneExists = await _context.Users
            .AnyAsync(u => u.PhoneNumber == newPhoneNumber && u.CountryCode == countryCode, cancellationToken);

        if (phoneExists)
            return AppErrors.ContactChangeErrors.PhoneAlreadyInUse;

        var dailyLimitResult = await EnsureDailyChangeLimit(userId, ContactType.Phone, cancellationToken);
        if (dailyLimitResult.Failed)
            return (Result<SmsResponse>)dailyLimitResult;

        return await _verificationCodeService.SendAsync(
            user,
            request.SubscriberId,
            $"{countryCode}{newPhoneNumber}",
            ContactType.Phone,
            VerificationCodeType.ChangePhoneNumber,
            cancellationToken);
    }

    public async Task<Result<SmsResponse>> RequestEmailChangeVerificationAsync(
        RequestEmailChangeVerificationCommand request, 
        CancellationToken cancellationToken)
    {
        var userId = _currentUserService.Id;
        if (string.IsNullOrWhiteSpace(userId))
            throw new NotFoundException(nameof(User));

        var user = await _context.Users
            .SingleOrDefaultAsync(u => u.Id == userId, cancellationToken) ??
            throw new NotFoundException(nameof(User), userId);

        var newEmail = request.NewEmail.Trim().ToLower();

        if (user.Email?.ToLower() == newEmail)
            return AppErrors.ContactChangeErrors.EmailAlreadyCurrent;

        bool emailExists = await _context.Users
            .AnyAsync(u => u.Email!.ToLower() == newEmail, cancellationToken);

        if (emailExists)
            return AppErrors.ContactChangeErrors.EmailAlreadyInUse;

        var dailyLimitResult = await EnsureDailyChangeLimit(userId, ContactType.Email, cancellationToken);
        if (!dailyLimitResult.Succeeded)
            return (Result<SmsResponse>)dailyLimitResult;

        return await _verificationCodeService.SendAsync(
            user,
            request.SubscriberId,
            newEmail,
            ContactType.Email,
            VerificationCodeType.ChangeEmail,
            cancellationToken);
    }

    public async Task<Result<SmsResponse>> RequestIdentityVerificationAsync(
        RequestIdentityVerificationCommand request,
        CancellationToken cancellationToken)
    {
        var userId = _currentUserService.Id;
        if (string.IsNullOrWhiteSpace(userId))
            throw new NotFoundException(nameof(User));

        var user = await _context.Users
            .SingleOrDefaultAsync(u => u.Id == userId, cancellationToken) ??
            throw new NotFoundException(nameof(User), userId);

        if (user.TwoFactorAttemptsCount >= _verificationCodeSetting.TwoFactorAttemptsMaxCnt)
            throw new RestApiResponseException(ErrorMessage.ExceededMessageAttempts);

        bool sent;
        string code;

        await _userManager.UpdateSecurityStampAsync(user);

        // Send to the opposite channel: changing email → verify via phone; changing phone → verify via email
        if (request.ChangeType == ContactType.Email)
        {
            if (string.IsNullOrWhiteSpace(user.PhoneNumber))
                return AppErrors.VerificationErrors.CannotSendCode;

            code = await _userManager.GenerateTwoFactorTokenAsync(user, TokenOptions.DefaultPhoneProvider);
            var message = SmsMessageTemplate.Get(user.PreferredLanguage, code);
            var smsResult = await _smsSenderService.SendMessage($"{user.CountryCode}{user.PhoneNumber}", message);
            sent = smsResult.Success;
        }
        else
        {
            if (string.IsNullOrWhiteSpace(user.Email))
                return AppErrors.VerificationErrors.CannotSendCode;

            code = await _userManager.GenerateTwoFactorTokenAsync(user, TokenOptions.DefaultEmailProvider);
            var (subject, plainText, htmlText) = VerificationEmailTemplate.Get(user.PreferredLanguage, code);
            sent = await _emailSenderService.SendEmailAsync(user.Email, subject, plainText, htmlText, cancellationToken);
        }

        if (!sent)
            return AppErrors.VerificationErrors.CannotSendCode;

        user.TwoFactorAttemptsCount++;
        user.IdentityVerifyFailedAttempts = 0;
        await _userManager.UpdateAsync(user);

        return Result<SmsResponse>.Success(new SmsResponse
        {
            Success = true,
            Code = code,
            ResendTime = _dateTime.Now.AddMinutes(2)
        });
    }

    public async Task<Result<bool>> VerifyIdentityAsync(
        VerifyIdentityCommand request,
        CancellationToken cancellationToken)
    {
        var userId = _currentUserService.Id;
        if (string.IsNullOrWhiteSpace(userId))
            throw new NotFoundException(nameof(User));

        var user = await _context.Users
            .SingleOrDefaultAsync(u => u.Id == userId, cancellationToken) ??
            throw new NotFoundException(nameof(User), userId);

        if (user.IdentityVerifyFailedAttempts >= _verificationCodeSetting.IdentityVerifyMaxAttempts)
        {
            return AppErrors.VerificationErrors.CodeCheckMaxCountExceeded;
        }

        var provider = request.ChangeType == ContactType.Email
            ? TokenOptions.DefaultPhoneProvider
            : TokenOptions.DefaultEmailProvider;

        var isValid = await _userManager.VerifyTwoFactorTokenAsync(user, provider, request.Code);
        if (!isValid)
        {
            user.IdentityVerifyFailedAttempts++;
            await _userManager.UpdateAsync(user);
            return AppErrors.VerificationErrors.InvalidCode;
        }

        user.TwoFactorAttemptsCount = 0;
        user.IdentityVerifyFailedAttempts = 0;
        await _userManager.UpdateAsync(user);

        return Result<bool>.Success(true);
    }

    private async Task<Result> EnsureDailyChangeLimit(string userId, ContactType contactType, CancellationToken cancellationToken)
    {
        var today = _dateTime.Now.Date;

        if (contactType == ContactType.Phone)
        {
            var requestsCount = await _context.VerificationCodes
                .Where(x => x.UserId == userId && x.Created == today && x.CodeType == VerificationCodeType.ChangePhoneNumber)
                .CountAsync(cancellationToken);

            if (requestsCount >= _verificationCodeSetting.MaxDailyPhoneChangeAttempts)
            {
                return AppErrors.ContactChangeErrors.DailyPhoneChangeLimitExceeded;
            }
        }
        else if (contactType == ContactType.Email)
        {
            var requestsCount = await _context.VerificationCodes
               .Where(x => x.UserId == userId && x.Created == today && x.CodeType == VerificationCodeType.ChangeEmail)
               .CountAsync(cancellationToken);

            if (requestsCount >= _verificationCodeSetting.MaxDailyEmailChangeAttempts)
            {
                return AppErrors.ContactChangeErrors.DailyEmailChangeLimitExceeded;
            }
        }

        return Result.Success();
    }
}
