using ArtsakhApp.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Application.People;
using ArtsakhApp.Application.Common.Exceptions;
using ArtsakhApp.Domain.Enums;
using ArtsakhApp.Application.People.Models.Commands;
using ArtsakhApp.Application.FileMetadataEntries.Models.Commands;
using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.WebIdentity.Users.Models.Commands;
using ArtsakhApp.Application._Settings;
using ArtsakhApp.Application._Settings.Models;
using ArtsakhApp.Application.TimeProvider;

namespace ArtsakhApp.WebIdentity.Users;

public class UserService : IUserService
{
    private readonly UserManager<User> _userManager;
    private readonly ICurrentUserService _currentUserService;
    private readonly IPersonService _personService;
    private readonly VerificationCodeSetting _verificationCodeSetting;
    private readonly IDateTime _dateTime;

    public UserService(
        UserManager<User> userManager,
        ICurrentUserService currentUserService,
        IPersonService personService,
        IApplicationSettings settings,
        IDateTime dateTime)
    {
        _userManager = userManager;
        _currentUserService = currentUserService;
        _personService = personService;
        _verificationCodeSetting = settings.VerificationCodeSetting;
        _dateTime = dateTime;
    }

    public async Task CompleteUserProfileAsync(
       PersonExtendedCommand request,
       List<CreateFileMetadataCommand> createFileRequests,
       CancellationToken cancellationToken)
    {
        var user = await _userManager.Users
            .FirstOrDefaultAsync(u => u.Id == _currentUserService.Id, cancellationToken) ?? throw new NotFoundException(nameof(User));

        if (user.PersonId == null)
            throw new RestApiResponseException("User does not have a person profile associated.");

        await _personService.CompletePersonProfileAsync(
            user.PersonId.Value, request, createFileRequests, cancellationToken);

        user.RegistrationStatus = RegistrationStatus.Completed;
            await _userManager.UpdateAsync(user);        
    }

    public async Task ChangePhoneNumberAsync(ChangePhoneNumberCommand request, CancellationToken cancellationToken)
    {
        var user = await _userManager.Users
            .FirstOrDefaultAsync(u => u.Id == _currentUserService.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(User), _currentUserService.Id!);

        var phoneNumber = $"{request.CountryCode.Trim()}{request.NewPhoneNumber.Trim()}";

        if (user.PendingPhoneNumber != phoneNumber)
            throw new RestApiResponseException("Phone number not verified.");

        EnsureContactChangeLimit(user, ContactType.Phone);

        user.CountryCode = request.CountryCode;
        user.PhoneNumber = request.NewPhoneNumber;
        user.UserName = $"{request.CountryCode}{request.NewPhoneNumber.Replace(" ", "")}";

        await _userManager.UpdateAsync(user);
    }

    public async Task ChangeEmailAsync(ChangeEmailCommand request, CancellationToken cancellationToken)
    {
        var user = await _userManager.Users
            .FirstOrDefaultAsync(u => u.Id == _currentUserService.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(User), _currentUserService.Id!);

        if (user.PendingEmail != request.NewEmail)
            throw new RestApiResponseException("Email not verified.");

        EnsureContactChangeLimit(user, ContactType.Email);

        user.Email = request.NewEmail;

        await _userManager.UpdateAsync(user);
    }

    private void EnsureContactChangeLimit(User user, ContactType type)
    {
        var now = _dateTime.Now;
        var today = now.Date;

        if (type == ContactType.Phone)
        {
            if (user.LastPhoneChangeDate?.Date == today)
            {
                if (user.DailyPhoneChangeAttempts >= _verificationCodeSetting.MaxDailyPhoneChanges)
                    throw new RestApiResponseException("You have reached the daily limit for phone number changes.");

                user.DailyPhoneChangeAttempts++;
            }
            else
            {
                user.LastPhoneChangeDate = now;
                user.DailyPhoneChangeAttempts = 1;
            }
        }
        else if (type == ContactType.Email)
        {
            if (user.LastEmailChangeDate?.Date == today)
            {
                if (user.DailyEmailChangeAttempts >= _verificationCodeSetting.MaxDailyEmailChanges)
                    throw new RestApiResponseException("You have reached the daily limit for email changes.");

                user.DailyEmailChangeAttempts++;
            }
            else
            {
                user.LastEmailChangeDate = now;
                user.DailyEmailChangeAttempts = 1;
            }
        }
    }
}
