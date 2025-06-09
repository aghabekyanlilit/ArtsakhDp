using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Settings;
using ArtsakhApp.Application._Settings.Models;
using ArtsakhApp.Application.Common.Exceptions;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.EmailSender;
using ArtsakhApp.Application.SmsSender;
using ArtsakhApp.Application.TimeProvider;
using ArtsakhApp.Application.VerificationCodes.Models;
using ArtsakhApp.Application.VerificationCodes.Responses;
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

    public VerificationCodeService(
        IApplicationDbContext context,
        IDateTime dateTime,
        ISmsSenderService smsSender,
        IApplicationSettings settings,
        IEmailSenderService emailSender)
    {
        _context = context;
        _dateTime = dateTime;
        _smsSender = smsSender;
        _verificationCodeSetting = settings.VerificationCodeSetting;
        _emailSender = emailSender;
    }

    public async Task<DateTime> CreateAsync(CreateVerificationCodeRequest request, User user, CancellationToken cancellationToken = default)
    {
        var tempCode = await _context.VerificationCodes
                        .SingleOrDefaultAsync(x => x.UserId == user.Id &&
                                                   x.SubscriberId == request.SubscriberId &&
                                                   x.CodeType == request.TempCodeType, cancellationToken);
        if (tempCode == null)
        {
            tempCode = new VerificationCode();
            _context.VerificationCodes.Add(tempCode);
        }

        if (tempCode.ResendTime > _dateTime.Now)
        {
            throw new RestApiResponseException(ErrorMessage.ResendTimeLimit);
        }

        if (tempCode.CodeCheckAttemptsCount == _verificationCodeSetting.ResendMaxAttempts)
        {
            tempCode.CodeCheckAttemptsCount = 0;
            user.FailedCodeAttemptsLockCount = ++user.FailedCodeAttemptsLockCount;
            user.CodeLockoutEndTime = _dateTime.Now.AddMinutes(user.FailedCodeAttemptsLockCount * _verificationCodeSetting.LockTime);
            await _context.SaveChangesAsync(cancellationToken);

            var remainingMinutes = user.CodeLockoutEndTime.HasValue
                ? (int)(user.CodeLockoutEndTime.Value - _dateTime.Now).TotalMinutes
                : 0;

            throw new RestApiResponseException(string.Format(ErrorMessage.SmsLockoutMessage, remainingMinutes));
        }

        tempCode.CodeCheckAttemptsCount = ++tempCode.CodeCheckAttemptsCount;

        tempCode.CodeHash = request.CodeHash;
        tempCode.Code = request.Code;
        tempCode.Contact = request.Contact;
        tempCode.ContactType = request.ContactType;
        tempCode.SubscriberId = request.SubscriberId;
        tempCode.UserId = user.Id;
        tempCode.ResendTime = _dateTime.Now.AddMinutes(_verificationCodeSetting.ResendInterval);
        tempCode.CodeType = request.TempCodeType;
        tempCode.ExpireAt = request.ContactType switch
        {
            ContactType.Phone => _dateTime.Now.AddMinutes(_verificationCodeSetting.SmsCodeExpiration),
            ContactType.Email => _dateTime.Now.AddMinutes(_verificationCodeSetting.EmailCodeExpiration),
            _ => throw new InvalidOperationException("Unsupported contact type")
        };

        await _context.SaveChangesAsync(cancellationToken);

        return tempCode.ResendTime;
    }

    public async Task<SmsResponse> SendAsync(
        User user,
        string subscriberId,
        ContactType contactType, 
        VerificationCodeType verificationCodeType,
        CancellationToken cancellationToken)
    {
        var code = _smsSender.GenerateTempCode();

        string contact = GetContact(user, contactType);

        var resendTime = await CreateAsync(new CreateVerificationCodeRequest
        {
            Code = code,
            Contact = contact,
            ContactType = contactType,
            CodeHash = _smsSender.HashTempCode(code),
            SubscriberId = subscriberId,
            TempCodeType = verificationCodeType
        }, user, cancellationToken);

        bool sendSuccess = await SendCodeAsync(contactType, contact, code);

        if (!sendSuccess)
        {
            await _context.SaveChangesAsync(cancellationToken);
            Log.Logger.Error("Failed to send verification code. Error: {ErrorMessage}", ErrorMessage.CannotSendCode);
            throw new RestApiResponseException(ErrorMessage.CannotSendCode);
        }

        if (verificationCodeType == VerificationCodeType.RegistrationPhoneNumberVerify)
            user.SmsVerificationAttempts++;
        else if (verificationCodeType == VerificationCodeType.EmailVerification)
            user.EmailVerificationAttempts++;

        await _context.SaveChangesAsync(cancellationToken);

        return new SmsResponse { Success = true, Code = code, ResendTime = resendTime };
    }

    private static string GetContact(User tempUser, ContactType contactType) => contactType switch
    {
        ContactType.Phone => tempUser.PhoneNumber ?? throw new RestApiResponseException("Phone number is required."),
        ContactType.Email => tempUser.Email ?? throw new RestApiResponseException("Email is required."),
        _ => throw new RestApiResponseException("Invalid contact type.")
    };

    private Task<bool> SendCodeAsync(ContactType contactType, string contact, string code) => contactType switch
    {
        ContactType.Phone => _smsSender.SendMessage(contact, code),
        ContactType.Email => _emailSender.SendEmailAsync(
           contact,
           "Ваш код подтверждения электронной почты",
           $"Ваш код для подтверждения: {code}",
           $"<p>Ваш код для подтверждения: <strong>{code}</strong></p>"
        ),
        _ => Task.FromResult(false)
    };

    public async Task<bool> CheckAsync(CheckVerificationCodeRequest request, CancellationToken cancellationToken = default)
    {
        var tempCode = await _context.VerificationCodes
            .SingleOrDefaultAsync(x => x.UserId == request.UserId
                                       && x.SubscriberId == request.SubscriberId
                                       && x.CodeType == request.CodeType,
                cancellationToken);

        if (tempCode == null)
            throw new NotFoundException(nameof(tempCode), request.SubscriberId);

        tempCode.CodeCheckAttemptsCount++;

        if (tempCode.CodeCheckAttemptsCount > _verificationCodeSetting.CodeCheckMaxCnt)
            throw new RestApiResponseException(ErrorMessage.CodeCheckMaxCnt);

        if (tempCode.ResendTime < _dateTime.Now)
            throw new RestApiResponseException(ErrorMessage.TempCodeExpired);

        var codeHash = _smsSender.HashTempCode(request.Code);

        if (tempCode.CodeHash != codeHash)
        {
            await _context.SaveChangesAsync(cancellationToken);
            throw new RestApiResponseException(ErrorMessage.InvalidCode);
        }

        _context.VerificationCodes.Remove(tempCode);
        await _context.SaveChangesAsync(cancellationToken);

        return true;
    }
}
