using ArtsakhApp.Application.PersonRelationships.Models.Queries;
using ArtsakhApp.Domain.Entities;

namespace ArtsakhApp.Application.PersonRelationships;
public partial class PersonRelationshipService
{
    private IQueryable<Person> BuildFilteredPeopleQuery(GetFamilyHeadsByFilterQuery query)
    {
        var peopleQueryable = context.People
           .AsNoTracking()
           .Where(p => p.User != null && p.MergedToPersonId == null)
           .Include(p => p.User)
           .Include(p => p.PersonTranslations)
           .AsQueryable();

        var phone = query.PhoneNumber?.Trim();
        var email = query.Email?.Trim().ToLower();
        var ssn = query.SocialCard?.Trim().ToLower();
        var documentNumber = query.IdentityDocumentNumber?.Trim().ToLower();
        var streetAndNumber = query.StreetAndNumber?.Trim().ToLower();

        if (!string.IsNullOrWhiteSpace(phone))
            peopleQueryable = peopleQueryable
                .Where(p => p.User != null && p.User.UserName!.Trim().Contains(phone));

        if (!string.IsNullOrWhiteSpace(email))
            peopleQueryable = peopleQueryable
                .Where(p => p.User != null && p.User.Email!.ToLower().Contains(email));

        if (!string.IsNullOrWhiteSpace(ssn))
            peopleQueryable = peopleQueryable
                .Where(p => p.SocialCard != null && p.SocialCard.ToLower().Contains(ssn));

        if (query.IdentityDocumentType.HasValue)
            peopleQueryable = peopleQueryable
                .Where(p => p.IdentityDocumentType == query.IdentityDocumentType);

        if (!string.IsNullOrWhiteSpace(documentNumber))
            peopleQueryable = peopleQueryable
                .Where(p => p.IdentityDocumentNumber!.ToLower().Contains(documentNumber));

        if (DateTime.TryParse(query.BirthdateStart, out var startDate))
            peopleQueryable = peopleQueryable
                .Where(p => p.Birthdate >= startDate.Date);

        if (DateTime.TryParse(query.BirthdateEnd, out var endDate))
            peopleQueryable = peopleQueryable
                .Where(p => p.Birthdate <= endDate.Date);

        if (query.RepublicId.HasValue)
            peopleQueryable = peopleQueryable
                .Where(p => p.RegistrationAddress.RepublicId == query.RepublicId);

        if (query.ProvinceId.HasValue)
            peopleQueryable = peopleQueryable
                .Where(p => p.RegistrationAddress.ProvinceId == query.ProvinceId);

        if (query.CommunityId.HasValue)
            peopleQueryable = peopleQueryable
                .Where(p => p.RegistrationAddress.CommunityId == query.CommunityId);

        if (!string.IsNullOrWhiteSpace(streetAndNumber))
            peopleQueryable = peopleQueryable
                .Where(p => p.RegistrationAddress.StreetAndNumber != null && p.RegistrationAddress.StreetAndNumber.ToLower().Contains(streetAndNumber));

        if (!string.IsNullOrWhiteSpace(query.FirstName))
        {
            var lower = query.FirstName.Trim().ToLower();
            peopleQueryable = peopleQueryable
                .Where(p => p.PersonTranslations
                    .Any(t => t.FirstName.Trim().ToLower().Contains(lower)));
        }

        if (!string.IsNullOrWhiteSpace(query.LastName))
        {
            var lower = query.LastName.Trim().ToLower();
            peopleQueryable = peopleQueryable
                .Where(p => p.PersonTranslations
                    .Any(t => t.LastName.Trim().ToLower().Contains(lower)));
        }

        if (!string.IsNullOrWhiteSpace(query.MiddleName))
        {
            var lower = query.MiddleName.Trim().ToLower();
            peopleQueryable = peopleQueryable
                .Where(p => p.PersonTranslations
                    .Any(t => t.MiddleName.Trim().ToLower().Contains(lower)));
        }

        if (query.VerificationStatus.HasValue)
            peopleQueryable = peopleQueryable
                   .Where(p => p.VerificationStatus == query.VerificationStatus);

        if (query.MinFamilyMembersCount.HasValue)
        {
            peopleQueryable = peopleQueryable
                .Where(p => p.RelationshipsFrom.Count() >= query.MinFamilyMembersCount.Value);
        }

        if (query.MaxFamilyMembersCount.HasValue)
        {
            peopleQueryable = peopleQueryable
                .Where(p => p.RelationshipsFrom.Count() <= query.MaxFamilyMembersCount.Value);
        }

        return peopleQueryable;
    }
}
