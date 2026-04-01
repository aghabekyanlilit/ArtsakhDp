using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Helpers.Translation;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.People.Models.Queries;
using ArtsakhApp.Application.People.Models.Responses;
using ArtsakhApp.Application.People.Models.Commands.Shared;
using ArtsakhApp.Application._Common.Exceptions;

namespace ArtsakhApp.Application.People.Queries;
public partial class PersonQueryService
{
    public async Task<Result<PersonSearchMinimalResponse?>> GetByIdentityAsync(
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

            return Result<PersonSearchMinimalResponse?>.Success(null);
        }

        var alreadyFamilyMember = await context.PersonRelationships
            .AsNoTracking()
            .AnyAsync(r => r.FromPersonId == currentPersonId && r.ToPersonId == person.Id, cancellationToken);

        if (alreadyFamilyMember)
            return AppErrors.PersonRelationshipErrors.AlreadyAttached;

        if (DateTime.TryParse(request.Birthdate, out var birthdate))
        {
            if (person.Birthdate.Date != birthdate.Date)
                return AppErrors.PersonErrors.DataMismatch;
        }

        var langCode = LanguageHelper.ToCode(request.Language);
        var translation = TranslationHelper.GetLocalizedTranslation(person.PersonTranslations, langCode);

        var firstName = translation?.FirstName;
        var lastName = translation?.LastName;
        var middleName = translation?.MiddleName;

        return Result<PersonSearchMinimalResponse?>.Success(
            new PersonSearchMinimalResponse
            {
                Id = person.Id,
                FullName = MaskFullName(firstName, lastName, middleName),
                Birthdate = person.Birthdate
            });
    }

    public async Task<PersonSearchMinimalResponse?> GetBySocialCardAsync(
        GetPersonBySocialCardQuery request,
        CancellationToken cancellationToken)
    {
        var person = await context.People
            .AsNoTracking()
            .Include(p => p.PersonTranslations)
            .FirstOrDefaultAsync(p => p.SocialCard == request.SocialCard, cancellationToken);

        if (person is null)
            return null;

        var langCode = LanguageHelper.ToCode(request.Language);
        var fullName = TranslationHelper.GetFullName(person.PersonTranslations, langCode, true);

        return new PersonSearchMinimalResponse
        {
            Id = person.Id,
            FullName = fullName,
            Birthdate = person.Birthdate,
            SocialCard = person.SocialCard
        };
    }

    private static string MaskFullName(string? firstName, string? lastName, string? middleName)
    {
        static string Mask(string? namePart)
        {
            if (string.IsNullOrWhiteSpace(namePart))
                return string.Empty;

            if (namePart.Length == 1)
                return namePart;

            return $"{namePart[0]}*****{namePart[^1]}";
        }

        var parts = new[] { firstName, lastName, middleName }
            .Select(Mask)
            .Where(m => !string.IsNullOrEmpty(m));

        return string.Join(" ", parts);
    }

    public async Task<CheckSocialCardResponse> GetPersonIdBySocialCardAsync(string socialCard, Guid? personId, CancellationToken cancellationToken)
    {
        var targetPersonId = (currentUserService.IsEmployee() && personId != null)
            ? personId
            : currentUserService.PersonId;

        if (targetPersonId != null)
        {
            var currentPerson = await context.People.AsNoTracking().FirstOrDefaultAsync(p => p.Id == targetPersonId, cancellationToken);
            if (currentPerson != null && !string.Equals(currentPerson.SocialCard, socialCard, StringComparison.OrdinalIgnoreCase))
            {
                bool hasLinkedData = await context.PersonRelationships
                    .AnyAsync(r => r.ToPersonId == targetPersonId || r.FromPersonId == targetPersonId, cancellationToken) ||
                             await context.AssetCoOwnerships.AnyAsync(a => a.PersonId == targetPersonId, cancellationToken);

                if (hasLinkedData && !currentUserService.IsEmployee())
                {
                    throw new RestApiResponseException(ValidationMessage.SocialCardLinkedRelationships);
                }
            }
        }

        var personInfo = await context.People
            .AsNoTracking()
            .Where(p => p.SocialCard == socialCard && p.IsLocalCitizen == true && p.MergedToPersonId == null)
            .Select(p => new
            {
                p.Id,
                HasUser = context.Users
                    .Any(u => u.PersonId == p.Id && u.PersonId != targetPersonId)
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (personInfo == null)
        {
            return new CheckSocialCardResponse { PersonId = null, HasUser = false };
        }

        return new CheckSocialCardResponse
        {
            PersonId = (personInfo.Id == targetPersonId || personInfo.HasUser)
                ? null
                : personInfo.Id,
            HasUser = personInfo.HasUser
        };
    }
}
