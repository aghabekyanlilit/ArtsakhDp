using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.PersonMergeHistories.Models.Queries;
using ArtsakhApp.Application.PersonMergeHistories.Models.Responses;
using ArtsakhApp.Application.VerificationStatusHistories.Models.Responses;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.PersonMergeHistories;
public class PersonMergeHistoryService(
    IApplicationDbContext context,
    ICurrentUserService currentUserService) : IPersonMergeHistoryService
{
    public async Task CreateAsync(
       Guid mergedPersonId,
       Guid retainedPersonId,
       CancellationToken cancellationToken)
    {
        var history = new PersonMergeHistory
        {
            MergedPersonId = mergedPersonId,
            RetainedPersonId = retainedPersonId,
            MergedAt = DateTime.UtcNow,
            MergedByUserId = currentUserService.Id!
        };

        await context.PersonMergeHistories.AddAsync(history, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }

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
