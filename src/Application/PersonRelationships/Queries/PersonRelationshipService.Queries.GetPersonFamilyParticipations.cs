using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.PersonRelationships.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.PersonRelationships;
public partial class PersonRelationshipService
{
    public async Task<List<FamilyParticipationResponse>> GetPersonFamilyParticipationsAsync(Guid? id, CancellationToken cancellationToken)
    {
        var personId = id ?? CurrentPersonId;

        var participations = await context.PersonRelationships
            .AsNoTracking()
            .Where(r => r.ToPersonId == personId && r.FromPerson != null)
            .Select(r => new
            {
                r.FromPersonId,
                r.RelationshipType,
                HeadPreferredLanguage = r.FromPerson.User != null
                    ? r.FromPerson.User.PreferredLanguage : Language.Hy,
                Translations = r.FromPerson.PersonTranslations
            })
            .ToListAsync(cancellationToken);

        var result = participations.Select(p =>
        {
            var langCode = p.HeadPreferredLanguage.ToCode();

            var firstName = TranslationHelper.GetLocalizedValue(p.Translations, langCode, t => t.FirstName);
            var lastName = TranslationHelper.GetLocalizedValue(p.Translations, langCode, t => t.LastName);
            var middleName = TranslationHelper.GetLocalizedValue(p.Translations, langCode, t => t.MiddleName);
            var fullName = $"{lastName} {firstName} {middleName}".Trim();

            return new FamilyParticipationResponse
            {
                HeadId = p.FromPersonId,
                HeadFullName = fullName,
                RelationshipType = p.RelationshipType
            };
        }).ToList();

        return result;
    }
}
