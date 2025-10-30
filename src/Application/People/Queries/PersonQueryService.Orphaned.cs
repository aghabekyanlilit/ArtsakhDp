using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.People.Models.Queries;
using ArtsakhApp.Application.People.Models.Responses;

namespace ArtsakhApp.Application.People.Queries;
public partial class PersonQueryService
{
    public async Task<PaginatedList<OrphanedPersonResponse>> GetOrphanedPeopleAsync(
        GetOrphanedPeopleQuery query,
        CancellationToken cancellationToken)
    {
        var langCode = query.Language.ToCode();

        var peopleQueryable = context.People
            .AsNoTracking()
            .Where(p => p.User == null
                && !p.RelationshipsTo.Any()
                && !p.RelationshipsFrom.Any()
                && !p.AssetCoOwnerships.Any())
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.SocialCard))
            peopleQueryable = peopleQueryable
                .Where(p => p.SocialCard.Contains(query.SocialCard));

        if (DateTime.TryParse(query.BirthdateStart, out var startDate))
            peopleQueryable = peopleQueryable
                .Where(p => p.Birthdate >= startDate.Date);

        if (DateTime.TryParse(query.BirthdateEnd, out var endDate))
            peopleQueryable = peopleQueryable
                .Where(p => p.Birthdate <= endDate.Date);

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

        var projectedQuery = peopleQueryable
            .Select(p => new
            {
                PersonId = p.Id,
                p.SocialCard,
                p.Birthdate,
                p.VerificationStatus,
                PersonTranslations = p.PersonTranslations.ToList(),
                CreatedAt = p.Created
            });

        var people = await projectedQuery
            .OrderByDescending(p => p.CreatedAt)
            .PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);

        var orphanedPeople = people.Items.Select(p =>
        {
            var firstName = TranslationHelper.GetLocalizedValue(p.PersonTranslations, langCode, t => t.FirstName);
            var lastName = TranslationHelper.GetLocalizedValue(p.PersonTranslations, langCode, t => t.LastName);
            var middleName = TranslationHelper.GetLocalizedValue(p.PersonTranslations, langCode, t => t.MiddleName);
            var fullName = $"{lastName} {firstName} {middleName}".Trim();

            return new OrphanedPersonResponse
            {
                PersonId = p.PersonId,
                FullName = fullName,
                SocialCard = p.SocialCard,
                Birthdate = p.Birthdate,
                VerificationStatus = p.VerificationStatus,
            };
        }).ToList();

        return new PaginatedList<OrphanedPersonResponse>(
            orphanedPeople,
            people.TotalCount,
            query.PageNumber,
            query.PageSize
        );
    }
}
