using ArtsakhApp.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using ArtsakhApp.Application._Common.Helpers;
using Microsoft.EntityFrameworkCore;
using ArtsakhApp.WebIdentity.Customers.Models.Queries;
using ArtsakhApp.WebIdentity.Customers.Models.Responses;
using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Domain.Enums;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application._Common.Mappings;

namespace ArtsakhApp.WebIdentity.Customers;

public class CustomerService(
    UserManager<User> userManager,
    IApplicationDbContext context) : ICustomerService
{
    public async Task<PaginatedList<CustomerResponse>> GetUsersByFilterAsync(
        GetUsersByFilterQuery query,
        CancellationToken cancellationToken)
    {
        var langCode = query.Language.ToCode();

        RegistrationStatus? regStatus = null;
        VerificationStatus? verStatus = null;

        if (query.Status.HasValue)
        {
            regStatus = UserProgressStatusMapper.RegistrationMap.TryGetValue(query.Status.Value, out var r) ? r : null;
            verStatus = UserProgressStatusMapper.VerificationMap.TryGetValue(query.Status.Value, out var v) ? v : null;
        }

        var usersQueryable = from user in userManager.Users
                             let roleCount = context.AspNetUserRoles.Count(r => r.UserId == user.Id)
                             where query.IsDisabled ? user.DisableDate != null : user.DisableDate == null && (
                                 roleCount == 1
                                 || (roleCount > 1 && user.RegistrationStatus != RegistrationStatus.InitialProfileCompleted))
                             select user;

        usersQueryable = usersQueryable.AsNoTracking();

        if (regStatus.HasValue)
            usersQueryable = usersQueryable.Where(u => u.RegistrationStatus == regStatus.Value);

        if (verStatus.HasValue)
            usersQueryable = usersQueryable.Where(u => u.Person.VerificationStatus == verStatus.Value);

        if (!string.IsNullOrWhiteSpace(query.PhoneNumber))
            usersQueryable = usersQueryable.Where(u => u.UserName!.Contains(query.PhoneNumber));

        if (!string.IsNullOrWhiteSpace(query.Email))
            usersQueryable = usersQueryable.Where(u => u.Email!.Contains(query.Email));

        if (!string.IsNullOrWhiteSpace(query.SocialCard))
            usersQueryable = usersQueryable.Where(u => u.Person.SocialCard.Contains(query.SocialCard));

        if (query.IdentityDocumentType.HasValue)
            usersQueryable = usersQueryable.Where(u => u.Person.IdentityDocumentType == query.IdentityDocumentType);

        if (!string.IsNullOrWhiteSpace(query.IdentityDocumentNumber))
            usersQueryable = usersQueryable.Where(u => u.Person.IdentityDocumentNumber!.Contains(query.IdentityDocumentNumber));

        if (DateTime.TryParse(query.BirthdateStart, out var startDate))
            usersQueryable = usersQueryable.Where(u => u.Person.Birthdate >= startDate.Date);

        if (DateTime.TryParse(query.BirthdateEnd, out var endDate))
            usersQueryable = usersQueryable.Where(u => u.Person.Birthdate <= endDate.Date);

        if (query.RepublicId.HasValue)
            usersQueryable = usersQueryable.Where(u => u.Person.RegistrationAddress.RepublicId == query.RepublicId);

        if (query.ProvinceId.HasValue)
            usersQueryable = usersQueryable.Where(u => u.Person.RegistrationAddress.ProvinceId == query.ProvinceId);

        if (query.CommunityId.HasValue)
            usersQueryable = usersQueryable.Where(u => u.Person.RegistrationAddress.CommunityId == query.CommunityId);

        if (!string.IsNullOrWhiteSpace(query.StreetAndNumber))
            usersQueryable = usersQueryable.Where(u => u.Person.RegistrationAddress.StreetAndNumber.Contains(query.StreetAndNumber));

        if (!string.IsNullOrWhiteSpace(query.Firstname))
        {
            var lower = query.Firstname.Trim().ToLower();
            usersQueryable = usersQueryable.Where(u => u.Person.PersonTranslations
                .Any(t => t.Firstname.Trim().ToLower().Contains(lower)));
        }

        if (!string.IsNullOrWhiteSpace(query.Lastname))
        {
            var lower = query.Lastname.Trim().ToLower();
            usersQueryable = usersQueryable.Where(u => u.Person.PersonTranslations
                .Any(t => t.Lastname.Trim().ToLower().Contains(lower)));
        }

        if (!string.IsNullOrWhiteSpace(query.Middlename))
        {
            var lower = query.Middlename.Trim().ToLower();
            usersQueryable = usersQueryable.Where(u => u.Person.PersonTranslations
                .Any(t => t.Middlename.Trim().ToLower().Contains(lower)));
        }

        var projectedQuery = usersQueryable
         .Select(u => new
         {
             u.Id,
             u.PersonId,
             u.UserName,
             u.Email,
             u.Person.SocialCard,
             u.Person.IsPreverified,
             u.Person.IdentityDocumentType,
             u.Person.IdentityDocumentNumber,
             u.Person.Birthdate,
             u.RegistrationStatus,
             u.Person.VerificationStatus,
             PersonTranslations = u.Person.PersonTranslations.ToList(),
             RegistrationAddress = new
             {
                 RepublicName = u.Person.RegistrationAddress!.Republic != null
                    ? u.Person.RegistrationAddress.Republic.RepublicContents
                        .Where(rc => rc.Language == query.Language)
                        .Select(rc => rc.Name)
                        .FirstOrDefault()
                    : null,
                 ProvinceName = u.Person.RegistrationAddress.Province != null
                    ? u.Person.RegistrationAddress.Province.ProvinceContents
                        .Where(pc => pc.Language == query.Language)
                        .Select(pc => pc.Name)
                        .FirstOrDefault()
                    : null,
                 CommunityName = u.Person.RegistrationAddress.Community != null
                    ? u.Person.RegistrationAddress.Community.CommunityContents
                        .Where(cc => cc.Language == query.Language)
                        .Select(cc => cc.Name)
                        .FirstOrDefault()
                    : null,
                 StreetAndNumber = u.Person.RegistrationAddress != null ? u.Person.RegistrationAddress.StreetAndNumber : null
             },
             u.CreatedAt,
             u.DisableDate,
             u.DisableReason
         });

        var users = await projectedQuery
            .OrderByDescending(u => u.CreatedAt)
            .PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);

        var customers = users.Items.Select(user =>
        {
            var firstName = TranslationHelper.GetLocalizedValue(user.PersonTranslations, langCode, t => t.Firstname);
            var lastName = TranslationHelper.GetLocalizedValue(user.PersonTranslations, langCode, t => t.Lastname);
            var middleName = TranslationHelper.GetLocalizedValue(user.PersonTranslations, langCode, t => t.Middlename);
            var fullName = $"{lastName} {firstName} {middleName}".Trim();

            UserProgressStatus status = user.RegistrationStatus == RegistrationStatus.InitialProfileCompleted
                ? UserProgressStatus.InitialProfileCompleted
                : UserProgressStatusMapper.VerificationMap
                    .FirstOrDefault(kv => kv.Value == user.VerificationStatus)
                    .Key;

            return new CustomerResponse
            {
                UserId = user.Id,
                PersonId = user.PersonId ?? Guid.Empty,
                FullName = fullName,
                PhoneNumber = user.UserName,
                Email = user.Email,
                SocialCard = user.SocialCard,
                IsPreverified = user.IsPreverified,
                IdentityDocumentType = user.IdentityDocumentType,
                IdentityDocumentNumber = user.IdentityDocumentNumber,
                Birthdate = user.Birthdate,
                RegistrationAddressResponse = new AddressResponse
                {
                    RepublicName = user.RegistrationAddress.RepublicName ?? "",
                    ProvinceName = user.RegistrationAddress.ProvinceName ?? "",
                    CommunityName = user.RegistrationAddress.CommunityName ?? "",
                    StreetAndNumber = user.RegistrationAddress.StreetAndNumber
                },
                Status = status,
                DisableDate = user.DisableDate,
                DisableReason = user.DisableReason
            };
        }).ToList();

        return new PaginatedList<CustomerResponse>(
            customers,
            users.TotalCount,
            query.PageNumber,
            query.PageSize
        );
    }
}
