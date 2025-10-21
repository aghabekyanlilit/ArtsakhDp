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

namespace ArtsakhApp.Application.ContactVerificationRequest;
public class ContactVerificationRequestService : IContactVerificationRequestService
{
    private readonly IApplicationDbContext _context;
    private readonly IVerificationCodeService _verificationCodeService;
    private readonly IDateTime _dateTime;
    private readonly ICurrentUserService _currentUserService;
    private readonly VerificationCodeSetting _verificationCodeSetting;

    public ContactVerificationRequestService(
        IApplicationDbContext context,
        IVerificationCodeService verificationCodeService,
        IDateTime dateTime,
        ICurrentUserService currentUserService,
        IApplicationSettings settings)
    {
        _context = context;
        _verificationCodeService = verificationCodeService;
        _dateTime = dateTime;
        _currentUserService = currentUserService;
        _verificationCodeSetting = settings.VerificationCodeSetting;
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

        if (user.PhoneNumber == request.NewPhoneNumber)
            return AppErrors.ContactChangeErrors.PhoneAlreadyCurrent;

        bool phoneExists = await _context.Users
            .AnyAsync(u => u.PhoneNumber == request.NewPhoneNumber && u.CountryCode == request.CountryCode, cancellationToken);

        if (phoneExists)
            return AppErrors.ContactChangeErrors.PhoneAlreadyInUse;

        var dailyLimitResult = await EnsureDailyChangeLimit(userId, ContactType.Phone, cancellationToken);
        if (dailyLimitResult.Failed)
            return (Result<SmsResponse>)dailyLimitResult;

        return await _verificationCodeService.SendAsync(
            user,
            request.SubscriberId,
            $"{request.CountryCode}{request.NewPhoneNumber}",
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

        if (user.Email == request.NewEmail)
            return AppErrors.ContactChangeErrors.EmailAlreadyCurrent;

        bool emailExists = await _context.Users
            .AnyAsync(u => u.Email == request.NewEmail, cancellationToken);

        if (emailExists)
            return AppErrors.ContactChangeErrors.EmailAlreadyInUse;

        var dailyLimitResult = await EnsureDailyChangeLimit(userId, ContactType.Email, cancellationToken);
        if (!dailyLimitResult.Succeeded)
            return (Result<SmsResponse>)dailyLimitResult;

        return await _verificationCodeService.SendAsync(
            user,
            request.SubscriberId,
            request.NewEmail,
            ContactType.Email,
            VerificationCodeType.ChangeEmail,
            cancellationToken);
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
               .CountAsync();

            if (requestsCount >= _verificationCodeSetting.MaxDailyEmailChangeAttempts)
            {
                return AppErrors.ContactChangeErrors.DailyEmailChangeLimitExceeded;
            }
        }

        return Result.Success();
    }
}
