using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application._Settings;
using ArtsakhApp.Application._Settings.Models;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.EmailSender;
using ArtsakhApp.Application.EmailTemplates;
using ArtsakhApp.Application.SmsSender;
using ArtsakhApp.Application.TimeProvider;
using ArtsakhApp.Application.VerificationCodes.Models;
using ArtsakhApp.Application.VerificationCodes.Models.Commands;
using ArtsakhApp.Application.VerificationCodes.Models.Responses;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;
using Serilog;

namespace ArtsakhApp.Application.VerificationCodes;
public class VerificationCodeService : IVerificationCodeService
{
    private readonly IApplicationDbContext _context;
    private readonly IDateTime _dateTime;
    private readonly ISmsSenderService _smsSender;
    private readonly VerificationCodeSetting _verificationCodeSetting;
    private readonly IEmailSenderService _emailSender;
    private readonly ICurrentUserService _currentUserService;

    public VerificationCodeService(
        IApplicationDbContext context,
        IDateTime dateTime,
        ISmsSenderService smsSender,
        IApplicationSettings settings,
        IEmailSenderService emailSender,
        ICurrentUserService currentUserService)
    {
        _context = context;
        _dateTime = dateTime;
        _smsSender = smsSender;
        _verificationCodeSetting = settings.VerificationCodeSetting;
        _emailSender = emailSender;
        _currentUserService = currentUserService;
    }

    public async Task<Result<DateTime>> CreateAsync(
        CreateVerificationCodeCommand request, 
        User user, 
        CancellationToken cancellationToken = default)
    {
        var verificationCode = await _context.VerificationCodes
                        .SingleOrDefaultAsync(x => x.UserId == user.Id &&
                                                   x.SubscriberId == request.SubscriberId &&
                                                   x.CodeType == request.VerificationCodeType, cancellationToken);
        if (verificationCode == null)
        {
            verificationCode = new VerificationCode();
            _context.VerificationCodes.Add(verificationCode);
        }

        if (verificationCode.ResendTime > _dateTime.Now)
        {
            return AppErrors.VerificationErrors.VerificationResendLimit;
        }

        if (verificationCode.CodeResendCount == _verificationCodeSetting.ResendMaxAttempts)
        {
            verificationCode.CodeCheckAttemptsCount = 0;
            verificationCode.CodeResendCount = 0;

            user.FailedCodeAttemptsLockCount = ++user.FailedCodeAttemptsLockCount;
            user.CodeLockoutEndTime = _dateTime.Now.AddMinutes(user.FailedCodeAttemptsLockCount * _verificationCodeSetting.LockTime);
            await _context.SaveChangesAsync(cancellationToken);

            return AppErrors.VerificationErrors.CreateUserLockedError(user.CodeLockoutEndTime.Value - _dateTime.Now);
        }

        verificationCode.CodeResendCount = ++verificationCode.CodeResendCount;

        verificationCode.CodeCheckAttemptsCount = 0;
        verificationCode.CodeHash = request.CodeHash;
        verificationCode.Code = request.Code;
        verificationCode.Contact = request.Contact;
        verificationCode.ContactType = request.ContactType;
        verificationCode.SubscriberId = request.SubscriberId;
        verificationCode.UserId = user.Id;
        verificationCode.ResendTime = _dateTime.Now.AddMinutes(_verificationCodeSetting.ResendInterval);
        verificationCode.CodeType = request.VerificationCodeType;
        verificationCode.ExpireAt = request.ContactType switch
        {
            ContactType.Phone => _dateTime.Now.AddMinutes(_verificationCodeSetting.SmsCodeExpiration),
            ContactType.Email => _dateTime.Now.AddMinutes(_verificationCodeSetting.EmailCodeExpiration),
            _ => throw new InvalidOperationException("Unsupported contact type")
        };

        await _context.SaveChangesAsync(cancellationToken);

        return Result<DateTime>.Success(verificationCode.ResendTime);
    }

    public async Task<Result<SmsResponse>> SendAsync(
        User user,
        string subscriberId,
        string? contact,
        ContactType contactType,
        VerificationCodeType verificationCodeType,
        CancellationToken cancellationToken)
    {
        var code = _smsSender.GenerateVerificationCode();

        if (string.IsNullOrWhiteSpace(contact))
        {
            contact = GetContact(user, contactType);
        }

        var createResult = await CreateAsync(new CreateVerificationCodeCommand
        {
            Code = code,
            Contact = contact,
            ContactType = contactType,
            CodeHash = _smsSender.HashVerificationCode(code),
            SubscriberId = subscriberId,
            VerificationCodeType = verificationCodeType
        }, user, cancellationToken);

        if (createResult.Failed)
            return Result<SmsResponse>.Failure(createResult.Error!);

        var lockoutExpired = user.MessageAttemptsLockoutEnd.HasValue && user.MessageAttemptsLockoutEnd.Value <= _dateTime.Now;
        if (lockoutExpired)
        {
            user.SmsVerificationAttempts = 0;
            user.EmailVerificationAttempts = 0;
            user.MessageAttemptsLockoutEnd = null;
        }

        bool sendSuccess = await SendCodeAsync(contactType, contact, code, user.PreferredLanguage);

        if (!sendSuccess)
        {
            await _context.SaveChangesAsync(cancellationToken);
            Log.Logger.Error("Failed to send verification code. Error: {ErrorMessage}", ErrorMessage.CannotSendCode);
            throw new RestApiResponseException(ErrorMessage.CannotSendCode);
        }

        if (verificationCodeType == VerificationCodeType.RegistrationPhoneNumberVerify)
        {
            user.SmsVerificationAttempts++;
            if (user.SmsVerificationAttempts >= _verificationCodeSetting.SmsAttemptsMaxCnt)
                user.MessageAttemptsLockoutEnd = _dateTime.Now.AddDays(7);
        }
        else if (verificationCodeType == VerificationCodeType.EmailVerification)
        {
            user.EmailVerificationAttempts++;
            if (user.EmailVerificationAttempts >= _verificationCodeSetting.EmailAttemptsMaxCnt)
                user.MessageAttemptsLockoutEnd = _dateTime.Now.AddDays(7);
        }

        await _context.SaveChangesAsync(cancellationToken);

        return Result<SmsResponse>.Success(new SmsResponse
        {
            Success = true,
            Code = code,
            ResendTime = createResult.Value
        });
    }

    private static string GetContact(User tempUser, ContactType contactType) => contactType switch
    {
        ContactType.Phone => tempUser.PhoneNumber ?? throw new RestApiResponseException(ErrorMessage.PhoneNumberRequired),
        ContactType.Email => tempUser.Email ?? throw new RestApiResponseException(ErrorMessage.EmailRequired),
        _ => throw new RestApiResponseException(ErrorMessage.InvalidContactType)
    };

    private async Task<bool> SendCodeAsync(ContactType contactType, string contact, string code, Language language)
    {
        switch (contactType)
        {
            case ContactType.Phone:
                var message = SmsMessageTemplate.Get(language, code);
                var result = await _smsSender.SendMessage(contact, message);
                return result.Success;
            case ContactType.Email:
                return await SendVerificationEmail(contact, code, language);
            default:
                return false;
        }
    }

    private Task<bool> SendVerificationEmail(string email, string code, Language language)
    {
        var (subject, plainText, htmlText) = VerificationEmailTemplate.Get(language, code);

        return _emailSender.SendEmailAsync(
            email,
            subject,
            plainText,
            htmlText
        );
    }

    public async Task<Result<bool>> CheckAsync(CheckVerificationCodeCommand request, CancellationToken cancellationToken = default)
    {
        var userId = request.UserId ?? _currentUserService.Id;

        if (string.IsNullOrWhiteSpace(userId))
            throw new NotFoundException(nameof(User));

        var user = await _context.Users.FirstOrDefaultAsync(x => x.Id == userId, cancellationToken) 
            ?? throw new NotFoundException(nameof(User));

        var verificationCode = await _context.VerificationCodes
            .SingleOrDefaultAsync(x => x.UserId == userId
                                       && x.SubscriberId == request.SubscriberId
                                       && x.CodeType == request.CodeType,
                cancellationToken);

        if (verificationCode == null)
            throw new NotFoundException(nameof(verificationCode), request.SubscriberId);

        verificationCode.CodeCheckAttemptsCount++;

        if (verificationCode.CodeCheckAttemptsCount > _verificationCodeSetting.CodeCheckMaxCnt)
        {
            return AppErrors.VerificationErrors.CodeCheckMaxCountExceeded;
        }

        if (verificationCode.ExpireAt < _dateTime.Now)
        {
            return AppErrors.VerificationErrors.VerificationCodeExpired;
        }

        var codeHash = _smsSender.HashVerificationCode(request.Code);

        if (verificationCode.CodeHash != codeHash)
        {
            await _context.SaveChangesAsync(cancellationToken);
            return AppErrors.VerificationErrors.InvalidCode;
        }

        if (request.CodeType == VerificationCodeType.ChangePhoneNumber)
        {
            user.PendingPhoneNumber = verificationCode.Contact;
        }
        else if (request.CodeType == VerificationCodeType.ChangeEmail)
        {
            user.PendingEmail = verificationCode.Contact;
        }

        _context.VerificationCodes.Remove(verificationCode);
        await _context.SaveChangesAsync(cancellationToken);

        return Result<bool>.Success(true);
    }
}
