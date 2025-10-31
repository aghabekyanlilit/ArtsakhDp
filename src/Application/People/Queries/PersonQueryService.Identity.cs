using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.People.Models.Queries;
using ArtsakhApp.Application.People.Models.Responses;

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

        var firstName = TranslationHelper.GetLocalizedValue(person.PersonTranslations, langCode, t => t.FirstName);
        var lastName = TranslationHelper.GetLocalizedValue(person.PersonTranslations, langCode, t => t.LastName);
        var middleName = TranslationHelper.GetLocalizedValue(person.PersonTranslations, langCode, t => t.MiddleName);

        return Result<PersonSearchMinimalResponse?>.Success(
            new PersonSearchMinimalResponse
            {
                Id = person.Id,
                FullName = MaskFullName(firstName, lastName, middleName),
                Birthdate = person.Birthdate
            });
    }

    public async Task<Result<PersonSearchMinimalResponse?>> GetBySocialCardAsync(
        GetPersonBySocialCardQuery request,
        CancellationToken cancellationToken)
    {
        var person = await context.People
            .AsNoTracking()
            .Include(p => p.PersonTranslations)
            .FirstOrDefaultAsync(p => p.SocialCard == request.SocialCard && p.MergedToPersonId == null, cancellationToken);

        if (person is null)
            return Result<PersonSearchMinimalResponse?>.Success(null);

        var langCode = LanguageHelper.ToCode(request.Language);

        var firstName = TranslationHelper.GetLocalizedValue(person.PersonTranslations, langCode, t => t.FirstName);
        var lastName = TranslationHelper.GetLocalizedValue(person.PersonTranslations, langCode, t => t.LastName);
        var middleName = TranslationHelper.GetLocalizedValue(person.PersonTranslations, langCode, t => t.MiddleName);

        var fullName = $"{lastName} {firstName} {middleName}".Trim();

        return Result<PersonSearchMinimalResponse?>.Success(
            new PersonSearchMinimalResponse
            {
                Id = person.Id,
                FullName = fullName,
                Birthdate = person.Birthdate
            });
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
}
