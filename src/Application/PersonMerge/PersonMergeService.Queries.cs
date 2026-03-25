using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Helpers.Translation;
using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.PersonMerge.Models.Queries;
using ArtsakhApp.Application.PersonMerge.Models.Responses;

namespace ArtsakhApp.Application.PersonMerge;
public partial class PersonMergeService
{
    public async Task<PaginatedList<PersonMergeHistoryResponse>> GetPaginatedAsync(
       GetPersonMergeHistoriesQuery query,
       CancellationToken cancellationToken)
    {
        var langCode = LanguageHelper.ToCode(query.Language);

        var queryable = context.PersonMergeHistories
            .AsNoTracking()
            .OrderByDescending(h => h.MergedAt)
            .Select(h => new
            {
                h.Id,
                h.MergedPerson,
                MergedPersonTranslations = h.MergedPerson.PersonTranslations,
                MergedPersonSocialCard = h.MergedPerson.SocialCard,
                h.MergedPersonOldSocialCard,
                h.RetainedPerson,
                RetainedPersonTranslations = h.RetainedPerson.PersonTranslations,
                RetainedPersonSocialCard = h.RetainedPerson.SocialCard,
                h.RetainedPersonOldSocialCard,
                h.MergedAt,
                MergedByUserProfile = h.MergedByUser.EmployeeProfile,
                MergedByUserEmail = h.MergedByUser.Email,
            });

        if (DateTime.TryParse(query.FromDate, out var fromDate))
            queryable = queryable.Where(h => h.MergedAt >= fromDate);

        if (DateTime.TryParse(query.ToDate, out var toDate))
            queryable = queryable.Where(h => h.MergedAt <= toDate);

        if (!string.IsNullOrWhiteSpace(query.PersonFirstName))
        {
            var firstName = query.PersonFirstName.Trim().ToLower();
            queryable = queryable.Where(h =>
                h.MergedPerson.PersonTranslations.Any(t => t.FirstName.ToLower().Contains(firstName)) ||
                h.RetainedPerson.PersonTranslations.Any(t => t.FirstName.ToLower().Contains(firstName))
            );
        }

        if (!string.IsNullOrWhiteSpace(query.PersonLastName))
        {
            var lastName = query.PersonLastName.Trim().ToLower();
            queryable = queryable.Where(h =>
                h.MergedPerson.PersonTranslations.Any(t => t.LastName.ToLower().Contains(lastName)) ||
                h.RetainedPerson.PersonTranslations.Any(t => t.LastName.ToLower().Contains(lastName))
            );
        }

        if (!string.IsNullOrWhiteSpace(query.SocialCard))
        {
            var sc = query.SocialCard.Trim().ToLower();
            queryable = queryable.Where(h =>
                (h.MergedPerson.SocialCard != null && h.MergedPerson.SocialCard.ToLower().Contains(sc)) ||
                (h.RetainedPerson.SocialCard != null && h.RetainedPerson.SocialCard.ToLower().Contains(sc))
            );
        }

        if (!string.IsNullOrWhiteSpace(query.OldSocialCard))
        {
            var oldSc = query.OldSocialCard.Trim().ToLower();

            queryable = queryable.Where(h =>
                (h.MergedPersonOldSocialCard != null &&
                 h.MergedPersonOldSocialCard.ToLower().Contains(oldSc)) ||
                (h.RetainedPersonOldSocialCard != null &&
                 h.RetainedPersonOldSocialCard.ToLower().Contains(oldSc))
            );
        }

        if (!string.IsNullOrWhiteSpace(query.UserFirstName))
        {
            var firstName = query.UserFirstName.Trim().ToLower();
            queryable = queryable.Where(h => h.MergedByUserProfile != null && h.MergedByUserProfile.FirstName.ToLower().Contains(firstName));
        }

        if (!string.IsNullOrWhiteSpace(query.UserLastName))
        {
            var lastName = query.UserLastName.Trim().ToLower();
            queryable = queryable.Where(h => h.MergedByUserProfile != null && h.MergedByUserProfile.LastName.ToLower().Contains(lastName));
        }

        if (!string.IsNullOrWhiteSpace(query.UserEmail))
        {
            var email = query.UserEmail.Trim().ToLower();
            queryable = queryable.Where(h => h.MergedByUserEmail != null && h.MergedByUserEmail.ToLower().Contains(email));
        }

        var mergeHistories = await queryable
            .PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);

        var mappedItems = mergeHistories.Items.Select(h =>
        {
            var mergedFullName = TranslationHelper.GetFullName(h.MergedPersonTranslations, langCode);

            var retainedFullName = TranslationHelper.GetFullName(h.RetainedPersonTranslations, langCode);

            var mergedByUser = h.MergedByUserProfile is not null
                ? $"{h.MergedByUserProfile.FirstName} {h.MergedByUserProfile.LastName}"
                : "Superadmin";

            return new PersonMergeHistoryResponse
            {
                Id = h.Id,
                MergedPersonId = h.MergedPerson.Id,
                MergedPersonFullName = mergedFullName,
                MergedPersonSocialCard = h.MergedPersonSocialCard,
                MergedPersonOldSocialCard = h.MergedPersonOldSocialCard,
                RetainedPersonFullName = retainedFullName,
                RetainedPersonSocialCard = h.RetainedPersonSocialCard,
                RetainedPersonOldSocialCard = h.RetainedPersonOldSocialCard,
                MergedAt = h.MergedAt,
                MergedByUser = mergedByUser!,
                MergedByUserEmail = h.MergedByUserEmail!
            };
        }).ToList();

        return new PaginatedList<PersonMergeHistoryResponse>(
            mappedItems,
            mergeHistories.TotalCount,
            query.PageNumber,
            query.PageSize
        );
    }
}
