using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application.MovableProperties.Models.Queries;
using ArtsakhApp.Application.MovableProperties.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.MovableProperties;
public partial class MovablePropertyService
{
    public async Task<List<MovablePropertyResponse>> GetFamilyMovablePropertiesAsync(
     GetFamilyMovablePropertiesQuery query,
     CancellationToken cancellationToken)
    {
        var langCode = LanguageHelper.ToCode(query.Language);

        var familyIds = await context.PersonRelationships
          .AsNoTracking()
          .Where(r => r.FromPersonId == query.HeadPersonId)
          .Select(r => r.ToPersonId)
          .ToListAsync(cancellationToken);

        familyIds.Add(query.HeadPersonId);

        var movables = await context.MovableProperties
            .AsNoTracking()
            .Where(b => b.PersonId != null && familyIds.Contains((Guid)b.PersonId))
            .OrderByDescending(b => b.Created)
            .Select(b => new
            {
                b.Id,
                b.Type,
                b.Brand,
                b.BodyType,
                b.ReleaseDate,
                b.VinCode,
                b.RegistrationNumber,
                b.HasCertificateFiles,
                b.HasTechnicalPassportFiles,
                b.VerificationStatus,
                b.Person.PersonTranslations,
                b.Person.SocialCard,
                b.Code,
                CoOwners = context.AssetCoOwnerships
                    .Where(a => a.AssetId == b.Id && a.AssetType == AssetType.MovableProperty)
                    .Select(a => new
                    {
                        a.Id,
                        a.PersonId,
                        a.OwnershipPercentage,
                        a.Person.SocialCard,
                        a.Person.PersonTranslations
                    }).ToList()
            })
            .ToListAsync(cancellationToken);

        var result = movables.Select(b => new MovablePropertyResponse
        {
            Id = b.Id,
            Type = b.Type,
            Brand = b.Brand,
            BodyType = b.BodyType,
            ReleaseDate = b.ReleaseDate,
            VinCode = b.VinCode,
            RegistrationNumber = b.RegistrationNumber,
            HasCertificateFiles = b.HasCertificateFiles,
            HasTechnicalPassportFiles = b.HasTechnicalPassportFiles,
            VerificationStatus = b.VerificationStatus,
            Code = b.Code,
            Owner = new OwnerResponse
            {
                FullName = TranslationHelper.GetLocalizedValue(b.PersonTranslations, langCode, t => t.FirstName) + " " +
                           TranslationHelper.GetLocalizedValue(b.PersonTranslations, langCode, t => t.LastName),
                SocialCard = b.SocialCard
            },
            CoOwners = [.. b.CoOwners.Select(co => new OwnerResponse
            {
                Id = co.PersonId,
                FullName = TranslationHelper.GetLocalizedValue(co.PersonTranslations, langCode, t => t.FirstName) + " " +
                           TranslationHelper.GetLocalizedValue(co.PersonTranslations, langCode, t => t.LastName),
                SocialCard = co.SocialCard,
                OwnershipPercentage = co.OwnershipPercentage
            })]
        }).ToList();

        return result;
    }
}
