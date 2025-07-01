using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application._Settings;
using ArtsakhApp.Application._Settings.Models;
using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.EmailSender;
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

    public async Task<Result<DateTime>> CreateAsync(CreateVerificationCodeCommand request, User user, CancellationToken cancellationToken = default)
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
            return AppErrors.VerificationResendLimit;
        }

        if (verificationCode.CodeResendCount == _verificationCodeSetting.ResendMaxAttempts)
        {
            verificationCode.CodeCheckAttemptsCount = 0;
            verificationCode.CodeResendCount = 0;

            user.FailedCodeAttemptsLockCount = ++user.FailedCodeAttemptsLockCount;
            user.CodeLockoutEndTime = _dateTime.Now.AddMinutes(user.FailedCodeAttemptsLockCount * _verificationCodeSetting.LockTime);
            await _context.SaveChangesAsync(cancellationToken);

            var remaining = user.CodeLockoutEndTime.Value - _dateTime.Now;
            var minutes = remaining.Minutes;
            var seconds = remaining.Seconds;

            var errorDetail = new ResultError(
                AppErrors.VerificationUserLocked.Code,
                $"You are locked out for {(minutes > 0 ? $"{minutes} minutes" : $"{seconds} seconds")}.",
                new Dictionary<string, object>
                {
                    ["LockoutMinutes"] = minutes,
                    ["LockoutSeconds"] = seconds
                }
            );

            return errorDetail;
        }

        verificationCode.CodeResendCount = ++verificationCode.CodeResendCount;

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

        return Result<SmsResponse>.Success(new SmsResponse
        {
            Success = true,
            Code = code,
            ResendTime = createResult.Value
        });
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
            return AppErrors.CodeCheckMaxCountExceeded;
        }

        if (verificationCode.ResendTime < _dateTime.Now)
        {
            return AppErrors.VerificationCodeExpired;
        }

        var codeHash = _smsSender.HashVerificationCode(request.Code);

        if (verificationCode.CodeHash != codeHash)
        {
            await _context.SaveChangesAsync(cancellationToken);
            return AppErrors.InvalidCode;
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
