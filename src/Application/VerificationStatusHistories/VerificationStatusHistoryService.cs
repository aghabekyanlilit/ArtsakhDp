using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.VerificationStatusHistories.Models.Queries;
using ArtsakhApp.Application.VerificationStatusHistories.Models.Responses;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.VerificationStatusHistories;
public class VerificationStatusHistoryService(
    IApplicationDbContext context,
    ICurrentUserService currentUserService) : IVerificationStatusHistoryService
{
    public async Task LogStatusChangeAsync(
       Guid entityId,
       VerificationEntityType entityType,
       VerificationStatus oldStatus,
       VerificationStatus newStatus,
       string? comment,
       CancellationToken cancellationToken)
    {
        if (oldStatus == newStatus)
            return;

        var history = new VerificationStatusHistory
        {
            EntityId = entityId,
            EntityType = entityType,
            OldStatus = oldStatus,
            NewStatus = newStatus,
            Comment = comment,
            ChangedByUserId = currentUserService.Id!
        };

        await context.VerificationStatusHistories.AddAsync(history, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<PaginatedList<VerificationStatusHistoryResponse>> GetHistoryByEntityIdAsync(
        GetVerificationStatusHistoryByEntityIdQuery query,
        CancellationToken cancellationToken)
    {
        var langCode = LanguageHelper.ToCode(query.Language);
    
        var historiesQuery =
             from history in context.VerificationStatusHistories
             join user in context.Users on history.ChangedByUserId equals user.Id
             where history.EntityId == query.EntityId
             orderby history.CreatedAt descending
             select new
             {
                 history.OldStatus,
                 history.NewStatus,
                 history.Comment,
                 history.CreatedAt,
                 user.Email,
                 UserTranslations = user.Person.PersonTranslations
             };

        var historiesPaged = await historiesQuery.PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);

        var mappedItems = historiesPaged.Items.Select(history =>
        {
            var changedByUserFullName = TranslationHelper.GetLocalizedValue(history.UserTranslations, langCode, t => t.Firstname) + " " +
                                        TranslationHelper.GetLocalizedValue(history.UserTranslations, langCode, t => t.Lastname);

            return new VerificationStatusHistoryResponse
            {
                OldStatus = history.OldStatus,
                NewStatus = history.NewStatus,
                Comment = history.Comment,
                CreatedAt = history.CreatedAt,
                ChangedByUser = changedByUserFullName.Trim(),
                ChangedByUserEmail = history.Email
            };
        }).ToList();

        return new PaginatedList<VerificationStatusHistoryResponse>(
            mappedItems,
            historiesPaged.TotalCount,
            query.PageNumber,
            query.PageSize
        );
    }
}
