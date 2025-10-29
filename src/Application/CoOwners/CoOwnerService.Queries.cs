using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application.CoOwners.Models.Queries;
using ArtsakhApp.Application.People.Models.Queries;
using ArtsakhApp.Application.PersonRelationships.Models.Responses;

namespace ArtsakhApp.Application.CoOwners;
public partial class CoOwnerService
{
    public async Task<Result<CoOwnerResponse?>> GetCoOwnerBySocialCardAsync(
        GetPersonByIdentityQuery request,
        CancellationToken cancellationToken)
    {
        var person = await context.People
            .AsNoTracking()
            .Include(p => p.PersonTranslations)
            .FirstOrDefaultAsync(p => p.SocialCard == request.SocialCard, cancellationToken);

        var currentPersonId = currentUserService.PersonId;
        var currentPerson = await context.People
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == currentPersonId, cancellationToken);

        if (currentPerson != null && currentPerson.SocialCard == request.SocialCard)
            return AppErrors.PersonErrors.DataMismatch;

        if (person == null)
        {
            if (UniqueSocialNumberGenerator.IsSystemGeneratedSSN(request.SocialCard))
            {
                return AppErrors.PersonErrors.InvalidSSN;
            }

            return Result<CoOwnerResponse?>.Success(null);
        }

        if (DateTime.TryParse(request.Birthdate, out var birthdate))
        {
            if (person.Birthdate.Date != birthdate.Date)
                return AppErrors.PersonErrors.DataMismatch;
        }

        var langCode = LanguageHelper.ToCode(request.Language);
        var fullName = TranslationHelper.GetLocalizedValue(person.PersonTranslations, langCode, t => t.FirstName) + " " +
                          NameHelper.GetLastNameInitial(TranslationHelper.GetLocalizedValue(person.PersonTranslations, langCode, t => t.LastName));

        return Result<CoOwnerResponse?>.Success(
           new CoOwnerResponse
           {
               Id = person.Id,
               FullName = fullName,
               SocialCard = person.SocialCard,
           });
    }

    public async Task<PaginatedList<CoOwnerResponse>> GetCoOwnersAsync(
        GetCoOwnersQuery query, 
        CancellationToken cancellationToken)
    {
        var langCode = query.Language.ToCode();

        var coOwnersQueryable = context.People
           .AsNoTracking()
           .Where(p => p.AssetCoOwnerships.Any())
           .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.SocialCard))
            coOwnersQueryable = coOwnersQueryable.Where(p => p.SocialCard.Contains(query.SocialCard));

        if (DateTime.TryParse(query.BirthdateStart, out var startDate))
            coOwnersQueryable = coOwnersQueryable.Where(p => p.Birthdate >= startDate.Date);

        if (DateTime.TryParse(query.BirthdateEnd, out var endDate))
            coOwnersQueryable = coOwnersQueryable.Where(p => p.Birthdate <= endDate.Date);

        if (!string.IsNullOrWhiteSpace(query.FirstName))
        {
            var lower = query.FirstName.Trim().ToLower();
            coOwnersQueryable = coOwnersQueryable
                .Where(p => p.PersonTranslations.Any(t => t.FirstName.Trim().ToLower().Contains(lower)));
        }

        if (!string.IsNullOrWhiteSpace(query.LastName))
        {
            var lower = query.LastName.Trim().ToLower();
            coOwnersQueryable = coOwnersQueryable
                .Where(p => p.PersonTranslations.Any(t => t.LastName.Trim().ToLower().Contains(lower)));
        }

        if (!string.IsNullOrWhiteSpace(query.MiddleName))
        {
            var lower = query.MiddleName.Trim().ToLower();
            coOwnersQueryable = coOwnersQueryable
                .Where(p => p.PersonTranslations.Any(t => t.MiddleName.Trim().ToLower().Contains(lower)));
        }

        var projectedQuery = coOwnersQueryable
            .Select(p => new
            {
                PersonId = p.Id,
                p.SocialCard,
                p.Birthdate,
                PersonTranslations = p.PersonTranslations.ToList(),
                CreatedAt = p.Created
            });

        var people = await projectedQuery
            .OrderByDescending(p => p.CreatedAt)
            .PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);

        var coOwners = people.Items.Select(p =>
        {
            var firstName = TranslationHelper.GetLocalizedValue(p.PersonTranslations, langCode, t => t.FirstName);
            var lastName = TranslationHelper.GetLocalizedValue(p.PersonTranslations, langCode, t => t.LastName);
            var middleName = TranslationHelper.GetLocalizedValue(p.PersonTranslations, langCode, t => t.MiddleName);
            var fullName = $"{lastName} {firstName} {middleName}".Trim();

            return new CoOwnerResponse
            {
                Id = p.PersonId,
                FullName = fullName,
                SocialCard = p.SocialCard,
                Birthdate = p.Birthdate
            };
        }).ToList();

        return new PaginatedList<CoOwnerResponse>(
            coOwners,
            people.TotalCount,
            query.PageNumber,
            query.PageSize
        );
    }
}
