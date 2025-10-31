using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Application.PersonRelationships.Models.Queries;
using ArtsakhApp.Application.PersonRelationships.Models.Responses;

namespace ArtsakhApp.Application.PersonRelationships;
public partial class PersonRelationshipService
{
    public async Task<PaginatedList<FamilyHeadResponse>> GetFamilyHeadsAsync(
        GetFamilyHeadsByFilterQuery query,
        CancellationToken cancellationToken)
    {
        var langCode = query.Language.ToCode();

        var peopleQueryable = BuildFilteredPeopleQuery(query);

        var projectedQuery = peopleQueryable
            .Select(p => new
            {
                PersonId = p.Id,
                PhoneNumber = p.User != null ? p.User.UserName : null,
                Email = p.User != null ? p.User.Email : null,
                p.SocialCard,
                p.IdentityDocumentType,
                p.IdentityDocumentNumber,
                p.Birthdate,
                PersonTranslations = p.PersonTranslations.ToList(),
                p.VerificationStatus,
                RegistrationAddress = new
                {
                    RepublicName = p.RegistrationAddress!.Republic != null
                        ? p.RegistrationAddress.Republic.RepublicContents
                            .Where(rc => rc.Language == query.Language)
                            .Select(rc => rc.Name)
                            .FirstOrDefault()
                        : null,
                    ProvinceName = p.RegistrationAddress.Province != null
                        ? p.RegistrationAddress.Province.ProvinceContents
                            .Where(pc => pc.Language == query.Language)
                            .Select(pc => pc.Name)
                            .FirstOrDefault()
                        : null,
                    CommunityName = p.RegistrationAddress.Community != null
                        ? p.RegistrationAddress.Community.CommunityContents
                            .Where(cc => cc.Language == query.Language)
                            .Select(cc => cc.Name)
                            .FirstOrDefault()
                        : null,
                    p.RegistrationAddress.StreetAndNumber
                },
                CreatedAt = p.Created,
                FamilyMembersCount = p.RelationshipsFrom.Count(),
            });

        var people = await projectedQuery
            .OrderByDescending(p => p.CreatedAt)
            .PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);

        var familyHeads = people.Items.Select(p =>
        {
            var firstName = TranslationHelper.GetLocalizedValue(p.PersonTranslations, langCode, t => t.FirstName);
            var lastName = TranslationHelper.GetLocalizedValue(p.PersonTranslations, langCode, t => t.LastName);
            var middleName = TranslationHelper.GetLocalizedValue(p.PersonTranslations, langCode, t => t.MiddleName);
            var fullName = $"{lastName} {firstName} {middleName}".Trim();

            return new FamilyHeadResponse
            {
                PersonId = p.PersonId,
                FullName = fullName,
                PhoneNumber = p.PhoneNumber,
                Email = p.Email,
                SocialCard = p.SocialCard,
                IdentityDocumentType = p.IdentityDocumentType,
                IdentityDocumentNumber = p.IdentityDocumentNumber,
                Birthdate = p.Birthdate,
                VerificationStatus = p.VerificationStatus,
                RegistrationAddressResponse = new AddressResponse
                {
                    RepublicName = p.RegistrationAddress.RepublicName ?? "",
                    ProvinceName = p.RegistrationAddress.ProvinceName ?? "",
                    CommunityName = p.RegistrationAddress.CommunityName ?? "",
                    StreetAndNumber = p.RegistrationAddress.StreetAndNumber
                },
                FamilyMembersCount = p.FamilyMembersCount
            };
        }).ToList();

        return new PaginatedList<FamilyHeadResponse>(
            familyHeads,
            people.TotalCount,
            query.PageNumber,
            query.PageSize
        );
    }
}
