using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Application.People.Models.Queries;
using ArtsakhApp.Application.People.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People.Queries;
public partial class PersonQueryService
{
    public async Task<PaginatedList<PersonResponse>> GetPeopleByFilterAsync(
        GetPeopleByFilterQuery query,
        CancellationToken cancellationToken)
    {
        var peopleQueryable = BuildPeopleFilterQuery(query);
        var now = DateTime.UtcNow;

        var projectedQuery = peopleQueryable
            .Select(p => new
            {
                IsUser = p.User != null,
                UserId = p.User != null ? p.User.Id : string.Empty,
                PersonId = p.Id,
                PhoneNumber = p.User != null ? p.User.UserName : null,
                Email = p.User != null ? p.User.Email : null,
                p.User,
                p.SocialCard,
                p.IsPreverified,
                p.IdentityDocumentType,
                p.IdentityDocumentNumber,
                p.Birthdate,
                p.VerificationStatus,
                Translations = p.PersonTranslations,
                RegistrationAddress = new
                {
                    RepublicContents = p.RegistrationAddress!.Republic != null
                        ? p.RegistrationAddress.Republic.RepublicContents
                        : null,
                    ProvinceContents = p.RegistrationAddress.Province != null
                        ? p.RegistrationAddress.Province.ProvinceContents
                        : null,
                    CommunityContents = p.RegistrationAddress.Community != null
                        ? p.RegistrationAddress.Community.CommunityContents
                        : null,
                    p.RegistrationAddress.StreetAndNumber
                },
                CreatedAt = p.Created,
                IsDisabled = p.User != null && p.User.DisableDate != null,
                DisableReason = p.User != null ? p.User.DisableReason : null,
                LockoutEnabled = p.User != null && p.User.LockoutEnd > now,
                MessageLockoutEnabled = p.User != null && p.User.MessageAttemptsLockoutEnd > now,
                ConversationId = p.User != null
                    ? p.User.Id != null
                        ? context.ConversationParticipants
                            .Where(cp => cp.UserId == p.User.Id && cp.Conversation.Type == ConversationType.Support)
                            .OrderByDescending(cp => cp.Conversation.CreatedAt)
                            .Select(cp => (Guid?)cp.ConversationId)
                            .FirstOrDefault()       
                        : null
                    : null
            });

        var people = await projectedQuery
            .OrderByDescending(p => p.CreatedAt)
            .PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);

        var customers = people.Items.Select(p =>
        {
            string? languageToUse = null;

            if (query.Language.HasValue)
            {
                if (query.ShowBaseOnly == true && p.User != null)
                    languageToUse = LanguageHelper.ToCode(p.User.PreferredLanguage);
                else
                    languageToUse = LanguageHelper.ToCode((Language)query.Language);
            }
            else if (p.User != null)
            {
                languageToUse = LanguageHelper.ToCode(p.User.PreferredLanguage);
            }

            else if (p.User == null)
            {
                languageToUse = p.Translations.OrderBy(t => t.Created).FirstOrDefault()?.Language;
            }

            var translation = languageToUse != null
                ? p.Translations.FirstOrDefault(t => t.Language == languageToUse)
                : p.Translations.FirstOrDefault();

            var fullName = translation != null
                ? $"{translation.LastName} {translation.FirstName} {translation.MiddleName}".Trim()
                : string.Empty;

            string? republicName = languageToUse != null
               ? p.RegistrationAddress.RepublicContents?.FirstOrDefault(rc => rc.Language == LanguageHelper.FromCode(languageToUse))?.Name
               : p.RegistrationAddress.RepublicContents?.FirstOrDefault()?.Name;

            string? provinceName = languageToUse != null
                ? p.RegistrationAddress.ProvinceContents?.FirstOrDefault(pc => pc.Language == LanguageHelper.FromCode(languageToUse))?.Name
                : p.RegistrationAddress.ProvinceContents?.FirstOrDefault()?.Name;

            string? communityName = languageToUse != null
                ? p.RegistrationAddress.CommunityContents?.FirstOrDefault(cc => cc.Language == LanguageHelper.FromCode(languageToUse))?.Name
                : p.RegistrationAddress.CommunityContents?.FirstOrDefault()?.Name;

            return new PersonResponse
            {
                IsUser = p.IsUser,
                UserId = p.UserId,
                PersonId = p.PersonId,
                FullName = fullName,
                PhoneNumber = p.PhoneNumber,
                Email = p.Email,
                SocialCard = p.SocialCard,
                IsPreverified = p.IsPreverified,
                IdentityDocumentType = p.IdentityDocumentType,
                IdentityDocumentNumber = p.IdentityDocumentNumber,
                Birthdate = p.Birthdate,
                RegistrationAddressResponse = new AddressResponse
                {
                    RepublicName = republicName ?? "",
                    ProvinceName = provinceName ?? "",
                    CommunityName = communityName ?? "",
                    StreetAndNumber = p.RegistrationAddress.StreetAndNumber
                },
                Status = p.VerificationStatus,
                IsDisabled = p.IsDisabled,
                DisableReason = p.DisableReason,
                LockoutEnabled = p.LockoutEnabled,
                MessageLockoutEnabled = p.MessageLockoutEnabled,
                AccountStatus = !p.IsUser ? null :
                    p.IsDisabled ? AccountStatus.Blocked :
                    p.LockoutEnabled ? AccountStatus.Locked :
                    p.MessageLockoutEnabled == true ? AccountStatus.MessageLockout :
                    AccountStatus.Active,
                ConversationId = p.ConversationId
            };
        }).ToList();

        return new PaginatedList<PersonResponse>(
            customers,
            people.TotalCount,
            query.PageNumber,
            query.PageSize
        );
    }
}
