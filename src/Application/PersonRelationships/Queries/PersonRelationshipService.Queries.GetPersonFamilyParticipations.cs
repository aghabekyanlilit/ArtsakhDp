using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Helpers.Translation;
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
            var fullName = TranslationHelper.GetFullName(p.Translations, langCode, true);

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
