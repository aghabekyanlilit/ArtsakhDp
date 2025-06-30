using ArtsakhApp.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.Common.Models;
using Microsoft.EntityFrameworkCore;
using ArtsakhApp.Application.Common.Mappings;
using ArtsakhApp.WebIdentity.Customers.Models.Queries;
using ArtsakhApp.WebIdentity.Customers.Models.Responses;
using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application.DbContexts;

namespace ArtsakhApp.WebIdentity.Customers;

public class CustomerService(
    UserManager<User> userManager,
    IApplicationDbContext context) : ICustomerService
{
    public async Task<PaginatedList<CustomerResponse>> GetUsersByProgressStatusAsync(
        GetUsersByProgressStatusQuery query,
        CancellationToken cancellationToken)
    {
        var langCode = query.Language.ToCode();

        var regStatus = UserProgressStatusMapper.RegistrationMap.TryGetValue(query.Status, out var r) ? r : null;
        var verStatus = UserProgressStatusMapper.VerificationMap.TryGetValue(query.Status, out var v) ? v : null;

        var usersQueryable = from user in userManager.Users
                         join userRole in context.AspNetUserRoles on user.Id equals userRole.UserId into rolesGroup
                         where rolesGroup.Count() == 1
                         select user;

        usersQueryable = usersQueryable
            .AsNoTracking()
            .Include(u => u.Person)
                .ThenInclude(p => p.PersonTranslations)
            .Include(u => u.Person.RegistrationAddress)
            .Where(u =>
                (!regStatus.HasValue || u.RegistrationStatus == regStatus.Value) &&
                (!verStatus.HasValue || u.Person.VerificationStatus == verStatus.Value));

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
            usersQueryable = usersQueryable.Where(u => u.UserName!.Contains(query.PhoneNumber));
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
            .Include(u => u.Person)
                .ThenInclude(p => p.RegistrationAddress)
                    .ThenInclude(a => a.Republic)
                        .ThenInclude(r => r.RepublicContents)
            .Include(u => u.Person)
                .ThenInclude(p => p.RegistrationAddress)
                    .ThenInclude(a => a.Province)
                        .ThenInclude(pv => pv.ProvinceContents)
            .Include(u => u.Person)
                .ThenInclude(p => p.RegistrationAddress)
                    .ThenInclude(a => a.Community)
                        .ThenInclude(c => c.CommunityContents)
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
                PhoneNumber = user.UserName,
                Email = user.Email,
                SocialCard = user.Person?.SocialCard,
                IsPreverified = user.Person?.IsPreverified ?? false,
                IdentityDocumentType = user.Person?.IdentityDocumentType,
                IdentityDocumentNumber = user.Person?.IdentityDocumentNumber,
                Birthdate = user.Person?.Birthdate,
                RegistrationAddressResponse = AddressMappingHelper.MapAddressLocalized(
                    user.Person?.RegistrationAddress,
                    langCode
                )
            };
        }).ToList();

        return new PaginatedList<CustomerResponse>(customers, usersQuery.TotalCount, query.PageNumber, query.PageSize);
    }
}
