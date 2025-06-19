using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.People;
using ArtsakhApp.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using ArtsakhApp.Application.Common.Exceptions;
using ArtsakhApp.Application.Common.Mappings;
using ArtsakhApp.WebIdentity.Customers.Models.Commands;
using ArtsakhApp.WebIdentity.Customers.Models.Queries;
using ArtsakhApp.WebIdentity.Customers.Models.Responses;

namespace ArtsakhApp.WebIdentity.Customers;

public class CustomerService(
    UserManager<User> userManager,
    IApplicationDbContext context,
    ICurrentUserService currentUserService) : ICustomerService
{
    public async Task<PaginatedList<CustomerResponse>> GetUsersByRegistrationStatusAsync(
        GetUsersByRegistrationStatusQuery query,
        CancellationToken cancellationToken)
    {
        var langCode = query.Language.ToCode();

        var usersQueryable = userManager.Users
                .Include(u => u.Person)
                    .ThenInclude(p => p.PersonTranslations)
                .Include(u => u.Person)
                    .ThenInclude(p => p.RegistrationAddress)
                .Where(u => u.RegistrationStatus == query.Status);

        if (!string.IsNullOrWhiteSpace(query.Firstname))
        {
            usersQueryable = usersQueryable.Where(u =>
                u.Person.PersonTranslations.Any(t =>
                    t.Firstname.ToLower().Contains(query.Firstname.ToLower())));
        }

        if (!string.IsNullOrWhiteSpace(query.Lastname))
        {
            usersQueryable = usersQueryable.Where(u =>
                u.Person.PersonTranslations.Any(t =>
                    t.Lastname.ToLower().Contains(query.Lastname.ToLower())));
        }

        if (!string.IsNullOrWhiteSpace(query.Middlename))
        {
            usersQueryable = usersQueryable.Where(u =>
                u.Person.PersonTranslations.Any(t =>
                    t.Middlename.ToLower().Contains(query.Middlename.ToLower())));
        }

        if (!string.IsNullOrWhiteSpace(query.PhoneNumber))
        {
            usersQueryable = usersQueryable.Where(u => u.PhoneNumber!.Contains(query.PhoneNumber));
        }

        if (!string.IsNullOrWhiteSpace(query.Email))
        {
            usersQueryable = usersQueryable.Where(u => u.Email!.Contains(query.Email));
        }

        if (!string.IsNullOrWhiteSpace(query.SocialCard))
        {
            usersQueryable = usersQueryable.Where(u => u.Person.SocialCard.Contains(query.SocialCard));
        }

        if (query.IdentityDocumentType.HasValue)
        {
            usersQueryable = usersQueryable.Where(u => u.Person.IdentityDocumentType == query.IdentityDocumentType);
        }

        if (!string.IsNullOrWhiteSpace(query.IdentityDocumentNumber))
        {
            usersQueryable = usersQueryable.Where(u => u.Person.IdentityDocumentNumber!.Contains(query.IdentityDocumentNumber));
        }

        if (DateTime.TryParse(query.BirthdateStart, out var startDate))
        {
            usersQueryable = usersQueryable.Where(u =>
                u.Person.Birthdate >= startDate.Date);
        }

        if (DateTime.TryParse(query.BirthdateEnd, out var endDate))
        {
            usersQueryable = usersQueryable.Where(u =>
                u.Person.Birthdate <= endDate.Date);
        }

        if (query.RepublicId.HasValue)
        {
            usersQueryable = usersQueryable.Where(u => u.Person.RegistrationAddress.RepublicId == query.RepublicId);
        }

        if (query.ProvinceId.HasValue)
        {
            usersQueryable = usersQueryable.Where(u => u.Person.RegistrationAddress.ProvinceId == query.ProvinceId);
        }

        if (query.CommunityId.HasValue)
        {
            usersQueryable = usersQueryable.Where(u => u.Person.RegistrationAddress.CommunityId == query.CommunityId);
        }

        if (!string.IsNullOrWhiteSpace(query.StreetAndNumber))
        {
            usersQueryable = usersQueryable.Where(u => u.Person.RegistrationAddress.StreetAndNumber!.Contains(query.StreetAndNumber));
        }

        var usersQuery = await usersQueryable
            .OrderByDescending(u => u.CreatedAt)
            .PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);

        var customers = usersQuery.Items.Select(user =>
        {
            var firstName = TranslationHelper.GetLocalizedValue(user.Person?.PersonTranslations, langCode, t => t.Firstname);
            var lastName = TranslationHelper.GetLocalizedValue(user.Person?.PersonTranslations, langCode, t => t.Lastname);
            var middleName = TranslationHelper.GetLocalizedValue(user.Person?.PersonTranslations, langCode, t => t.Middlename);
            var fullName = $"{lastName} {firstName} {middleName}".Trim();

            return new CustomerResponse
            {
                UserId = user.Id,
                PersonId = user.PersonId ?? Guid.Empty,
                FullName = fullName,
                PhoneNumber = user.PhoneNumber,
                Email = user.Email,
                SocialCard = user.Person?.SocialCard,
                IdentityDocumentType = user.Person?.IdentityDocumentType,
                IdentityDocumentNumber = user.Person?.IdentityDocumentNumber,
                Birthdate = user.Person?.Birthdate,
                RegistrationBrief = user.Person?.RegistrationBrief,
                RegistrationStatus = user.RegistrationStatus
            };
        }).ToList();

        return new PaginatedList<CustomerResponse>(customers, usersQuery.TotalCount, query.PageNumber, query.PageSize);
    }

    public async Task ChangeRegistrationStatusAsync(ChangeRegistrationStatusCommand request, CancellationToken cancellationToken)
    {
        var currentUserId = currentUserService.Id;

        if (string.IsNullOrEmpty(currentUserId))
            throw new RestApiResponseException("Unauthorized access.");

        var requiredActionType = request.RegistrationStatus switch
        {
            RegistrationStatus.InProgress => ActionType.Process,
            RegistrationStatus.UnderReview => ActionType.Review,
            RegistrationStatus.Approved => ActionType.Approve,
            RegistrationStatus.Rejected => ActionType.Reject,
            _ => ActionType.None
        };

        if (requiredActionType == ActionType.None)
            throw new RestApiResponseException("Invalid status change target.");

        var hasPermission = await context.EmployeePermissions.AnyAsync(p =>
            p.UserId == currentUserId &&
            p.InformationType == InformationType.Person &&
            p.ActionType == requiredActionType, cancellationToken);

        if (!hasPermission)
            throw new RestApiResponseException($"Missing permission: {requiredActionType} on Person.");

        var user = await userManager.Users
            .FirstOrDefaultAsync(u => u.Id == request.UserId, cancellationToken)
             ?? throw new NotFoundException(nameof(User), request.UserId);

        if (user.RegistrationStatus == RegistrationStatus.None ||
            user.RegistrationStatus == RegistrationStatus.InitialProfileCompleted)
        {
            throw new RestApiResponseException("Invalid source status.");
        }

        user.RegistrationStatus = request.RegistrationStatus;
        await context.SaveChangesAsync(cancellationToken);
    }
}
