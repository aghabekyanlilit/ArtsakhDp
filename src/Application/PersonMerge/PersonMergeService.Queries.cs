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
                h.MergedPersonId,
                MergedPersonTranslations = h.MergedPerson.PersonTranslations,
                h.RetainedPersonId,
                RetainedPersonTranslations = h.RetainedPerson.PersonTranslations,
                h.MergedAt,
                h.MergedByUserId,
                MergedByUserName = h.MergedByUser.UserName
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

            return new PersonMergeHistoryResponse
            {
                Id = h.Id,
                MergedPersonId = h.MergedPersonId,
                MergedPersonFullName = mergedFullName,
                RetainedPersonId = h.RetainedPersonId,
                RetainedPersonFullName = retainedFullName,
                MergedAt = h.MergedAt,
                MergedByUserId = h.MergedByUserId,
                MergedByUserName = h.MergedByUserName!,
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
