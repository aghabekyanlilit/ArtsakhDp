using ArtsakhApp.Application._Common.Helpers;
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
                MergedPersonTranslations = h.MergedPerson.PersonTranslations,
                MergedPersonSocialCard = h.MergedPerson.SocialCard,
                RetainedPersonTranslations = h.RetainedPerson.PersonTranslations,
                RetainedPersonSocialCard = h.RetainedPerson.SocialCard,
                h.MergedAt,
                MergedByUserProfile = h.MergedByUser.EmployeeProfile,
                MergedByUserEmail = h.MergedByUser.Email,
            });

        var mergeHistories = await queryable
            .PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);

        var mappedItems = mergeHistories.Items.Select(h =>
        {
            var mergedFullName = TranslationHelper.GetLocalizedValue(
                h.MergedPersonTranslations, langCode, t => t.FirstName) + " " +
                TranslationHelper.GetLocalizedValue(h.MergedPersonTranslations, langCode, t => t.LastName);

            var retainedFullName = TranslationHelper.GetLocalizedValue(
                h.RetainedPersonTranslations, langCode, t => t.FirstName) + " " +
                TranslationHelper.GetLocalizedValue(h.RetainedPersonTranslations, langCode, t => t.LastName);

            var mergedByUser = h.MergedByUserProfile is not null
                ? $"{h.MergedByUserProfile.FirstName} {h.MergedByUserProfile.LastName}"
                : "Superadmin";

            return new PersonMergeHistoryResponse
            {
                Id = h.Id,
                MergedPersonFullName = mergedFullName,
                MergedPersonSocialCard = h.MergedPersonSocialCard,
                RetainedPersonFullName = retainedFullName,
                RetainedPersonSocialCard = h.RetainedPersonSocialCard,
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
