using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Application.People.Models.Queries;
using ArtsakhApp.Application.People.Models.Responses;
using ArtsakhApp.Domain.Entities;

namespace ArtsakhApp.Application.People.Queries;
public partial class PersonQueryService
{
    public async Task<PaginatedList<PersonForNotificationResponse>> GetPeopleForNotificationAsync(
        GetPeopleForNotificationQuery query,
        CancellationToken cancellationToken)
    {
        var langCode = query.Language.ToCode();
        var customersQueryable = GetUsersForNotification(query);

        var projectedQuery = customersQueryable
         .Select(u => new
         {
             u.Id,
             UserName = u.User != null ? u.User.UserName : string.Empty,
             Email = u.User != null ? u.User.Email : string.Empty,
             u.SocialCard,
             u.Birthdate,
             u.VerificationStatus,
             PersonTranslations = u.PersonTranslations.ToList(),
             RegistrationAddress = new
             {
                 RepublicName = u.RegistrationAddress!.Republic != null
                    ? u.RegistrationAddress.Republic.RepublicContents
                        .Where(rc => rc.Language == query.Language)
                        .Select(rc => rc.Name)
                        .FirstOrDefault()
                    : null,
                 ProvinceName = u.RegistrationAddress.Province != null
                    ? u.RegistrationAddress.Province.ProvinceContents
                        .Where(pc => pc.Language == query.Language)
                        .Select(pc => pc.Name)
                        .FirstOrDefault()
                    : null,
                 CommunityName = u.RegistrationAddress.Community != null
                    ? u.RegistrationAddress.Community.CommunityContents
                        .Where(cc => cc.Language == query.Language)
                        .Select(cc => cc.Name)
                        .FirstOrDefault()
                    : null,
                 StreetAndNumber = u.RegistrationAddress != null ? u.RegistrationAddress.StreetAndNumber : null
             },
             ResidentialAddress = new
             {
                 RepublicName = u.ResidentialAddress!.Republic != null
                    ? u.ResidentialAddress.Republic.RepublicContents
                        .Where(rc => rc.Language == query.Language)
                        .Select(rc => rc.Name)
                        .FirstOrDefault()
                    : null,
                 ProvinceName = u.ResidentialAddress.Province != null
                    ? u.ResidentialAddress.Province.ProvinceContents
                        .Where(pc => pc.Language == query.Language)
                        .Select(pc => pc.Name)
                        .FirstOrDefault()
                    : null,
                 CommunityName = u.ResidentialAddress.Community != null
                    ? u.ResidentialAddress.Community.CommunityContents
                        .Where(cc => cc.Language == query.Language)
                        .Select(cc => cc.Name)
                        .FirstOrDefault()
                    : null,
                 StreetAndNumber = u.ResidentialAddress != null ? u.ResidentialAddress.StreetAndNumber : null
             },
             Birthplace = new
             {
                 RepublicName = u.Birthplace!.Republic != null
                    ? u.Birthplace.Republic.RepublicContents
                        .Where(rc => rc.Language == query.Language)
                        .Select(rc => rc.Name)
                        .FirstOrDefault()
                    : null,
                 ProvinceName = u.Birthplace.Province != null
                    ? u.Birthplace.Province.ProvinceContents
                        .Where(pc => pc.Language == query.Language)
                        .Select(pc => pc.Name)
                        .FirstOrDefault()
                    : null,
                 CommunityName = u.Birthplace.Community != null
                    ? u.Birthplace.Community.CommunityContents
                        .Where(cc => cc.Language == query.Language)
                        .Select(cc => cc.Name)
                        .FirstOrDefault()
                    : null,
                 StreetAndNumber = u.Birthplace != null ? u.Birthplace.StreetAndNumber : null
             },
             u.Created
         });

        var users = await projectedQuery
            .OrderByDescending(u => u.Created)
            .PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);

        var customers = users.Items.Select(user =>
        {
            var firstName = TranslationHelper.GetLocalizedValue(user.PersonTranslations, langCode, t => t.FirstName);
            var lastName = TranslationHelper.GetLocalizedValue(user.PersonTranslations, langCode, t => t.LastName);
            var middleName = TranslationHelper.GetLocalizedValue(user.PersonTranslations, langCode, t => t.MiddleName);
            var fullName = $"{lastName} {firstName} {middleName}".Trim();

            return new PersonForNotificationResponse
            {
                PersonId = user.Id,
                FullName = fullName,
                PhoneNumber = user.UserName,
                Email = user.Email,
                SocialCard = user.SocialCard,
                Birthdate = user.Birthdate,
                RegistrationAddressResponse = new AddressResponse
                {
                    RepublicName = user.RegistrationAddress.RepublicName ?? "",
                    ProvinceName = user.RegistrationAddress.ProvinceName ?? "",
                    CommunityName = user.RegistrationAddress.CommunityName ?? "",
                    StreetAndNumber = user.RegistrationAddress.StreetAndNumber
                },
                ResidentialAddressResponse = new AddressResponse
                {
                    RepublicName = user.ResidentialAddress.RepublicName ?? "",
                    ProvinceName = user.ResidentialAddress.ProvinceName ?? "",
                    CommunityName = user.ResidentialAddress.CommunityName ?? "",
                    StreetAndNumber = user.ResidentialAddress.StreetAndNumber
                },
                BirthplaceResponse = new AddressResponse
                {
                    RepublicName = user.Birthplace.RepublicName ?? "",
                    ProvinceName = user.Birthplace.ProvinceName ?? "",
                    CommunityName = user.Birthplace.CommunityName ?? "",
                    StreetAndNumber = user.Birthplace.StreetAndNumber
                },
                Status = user.VerificationStatus,
            };
        }).ToList();

        return new PaginatedList<PersonForNotificationResponse>(
            customers,
            users.TotalCount,
            query.PageNumber,
            query.PageSize
        );
    }

    public IQueryable<Person> GetUsersForNotification(GetPeopleForNotificationQuery query)
    {
        var customersQueryable = context.People
            .AsNoTracking()
            .Where(p => p.User != null && p.User.DisableDate == null)
            .AsQueryable();

        if (query.Status.HasValue)
            customersQueryable = customersQueryable.Where(u => u.VerificationStatus == query.Status.Value);

        if (DateTime.TryParse(query.BirthdateStart, out var startDate))
            customersQueryable = customersQueryable.Where(u => u.Birthdate >= startDate.Date);

        if (DateTime.TryParse(query.BirthdateEnd, out var endDate))
            customersQueryable = customersQueryable.Where(u => u.Birthdate <= endDate.Date);

        if (query.Gender.HasValue)
            customersQueryable = customersQueryable.Where(u => u.Gender == query.Gender);

        if (query.RegistrationAddressRepublicId.HasValue)
            customersQueryable = customersQueryable.Where(u => u.RegistrationAddress.RepublicId == query.RegistrationAddressRepublicId);

        if (query.RegistrationAddressProvinceId.HasValue)
            customersQueryable = customersQueryable.Where(u => u.RegistrationAddress.ProvinceId == query.RegistrationAddressProvinceId);

        if (query.RegistrationAddressCommunityId.HasValue)
            customersQueryable = customersQueryable.Where(u => u.RegistrationAddress.CommunityId == query.RegistrationAddressCommunityId);

        if (query.ResidentialAddressRepublicId.HasValue)
            customersQueryable = customersQueryable.Where(u => u.ResidentialAddress.RepublicId == query.ResidentialAddressRepublicId);

        if (query.ResidentialAddressProvinceId.HasValue)
            customersQueryable = customersQueryable.Where(u => u.ResidentialAddress.ProvinceId == query.ResidentialAddressProvinceId);

        if (query.ResidentialAddressCommunityId.HasValue)
            customersQueryable = customersQueryable.Where(u => u.ResidentialAddress.CommunityId == query.ResidentialAddressCommunityId);

        if (query.BirthplaceRepublicId.HasValue)
            customersQueryable = customersQueryable.Where(u => u.Birthplace.RepublicId == query.BirthplaceRepublicId);

        if (query.BirthplaceProvinceId.HasValue)
            customersQueryable = customersQueryable.Where(u => u.Birthplace.ProvinceId == query.BirthplaceProvinceId);

        if (query.BirthplaceCommunityId.HasValue)
            customersQueryable = customersQueryable.Where(u => u.Birthplace.CommunityId == query.BirthplaceCommunityId);

        return customersQueryable;
    }
}
