using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.People.Models.Queries;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People.Queries;
public partial class PersonQueryService
{
    private IQueryable<Person> BuildPeopleFilterQuery(GetPeopleByFilterQuery query)
    {
        var peopleQueryable = context.People
            .AsNoTracking()
            .Where(p => (query.IsDisabled
                            ? (p.User != null && p.User.DisableDate != null)
                            : (p.User == null || p.User.DisableDate == null))
                        && !(p.User == null && !p.RelationshipsTo.Any())
                        && p.MergedToPersonId == null)
            .AsQueryable();

        if (query.Status.HasValue)
            peopleQueryable = peopleQueryable.Where(p => p.VerificationStatus == query.Status.Value);

        if (!string.IsNullOrWhiteSpace(query.PhoneNumber))
            peopleQueryable = peopleQueryable.Where(p => p.User != null && p.User.UserName!.Contains(query.PhoneNumber.Trim()));

        if (!string.IsNullOrWhiteSpace(query.Email))
            peopleQueryable = peopleQueryable.Where(p => p.User != null && p.User.Email!.Contains(query.Email.Trim()));

        if (!string.IsNullOrWhiteSpace(query.SocialCard))
            peopleQueryable = peopleQueryable.Where(p => p.SocialCard != null && p.SocialCard.Contains(query.SocialCard.Trim()));

        if (query.IdentityDocumentType.HasValue)
            peopleQueryable = peopleQueryable.Where(p => p.IdentityDocumentType == query.IdentityDocumentType);

        if (!string.IsNullOrWhiteSpace(query.IdentityDocumentNumber))
            peopleQueryable = peopleQueryable.Where(p => p.IdentityDocumentNumber!.Contains(query.IdentityDocumentNumber.Trim()));

        if (DateTime.TryParse(query.BirthdateStart, out var startDate))
            peopleQueryable = peopleQueryable.Where(p => p.Birthdate >= startDate.Date);

        if (DateTime.TryParse(query.BirthdateEnd, out var endDate))
            peopleQueryable = peopleQueryable.Where(p => p.Birthdate <= endDate.Date);

        if (query.RepublicId.HasValue)
            peopleQueryable = peopleQueryable.Where(p => p.RegistrationAddress.RepublicId == query.RepublicId);

        if (query.ProvinceId.HasValue)
            peopleQueryable = peopleQueryable.Where(p => p.RegistrationAddress.ProvinceId == query.ProvinceId);

        if (query.CommunityId.HasValue)
            peopleQueryable = peopleQueryable.Where(p => p.RegistrationAddress.CommunityId == query.CommunityId);

        if (!string.IsNullOrWhiteSpace(query.StreetAndNumber))
            peopleQueryable = peopleQueryable.Where(p => p.RegistrationAddress.StreetAndNumber != null && p.RegistrationAddress.StreetAndNumber.Contains(query.StreetAndNumber.Trim()));

        if (!string.IsNullOrWhiteSpace(query.FirstName))
        {
            var lower = query.FirstName.Trim().ToLower();
            peopleQueryable = peopleQueryable.Where(p => p.PersonTranslations.Any(t => t.FirstName.Trim().ToLower().Contains(lower)));
        }

        if (!string.IsNullOrWhiteSpace(query.LastName))
        {
            var lower = query.LastName.Trim().ToLower();
            peopleQueryable = peopleQueryable.Where(p => p.PersonTranslations.Any(t => t.LastName.Trim().ToLower().Contains(lower)));
        }

        if (!string.IsNullOrWhiteSpace(query.MiddleName))
        {
            var lower = query.MiddleName.Trim().ToLower();
            peopleQueryable = peopleQueryable.Where(p => p.PersonTranslations.Any(t => t.MiddleName.Trim().ToLower().Contains(lower)));
        }

        if (query.IsUser.HasValue)
            peopleQueryable = query.IsUser.Value
                ? peopleQueryable.Where(p => p.User != null)
                : peopleQueryable.Where(p => p.User == null);

        if (query.Language.HasValue)
        {
            if (query.ShowBaseOnly == true)
                peopleQueryable = peopleQueryable.Where(p => p.User != null && p.User.PreferredLanguage == query.Language);
            else
                peopleQueryable = peopleQueryable.Where(p => p.PersonTranslations.Any(t => t.Language == LanguageHelper.ToCode((Language)query.Language)));
        }

        return peopleQueryable;
    }
}
