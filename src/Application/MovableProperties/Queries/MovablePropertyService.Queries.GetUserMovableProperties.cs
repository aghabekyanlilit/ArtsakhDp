using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application.MovableProperties.Models.Queries;
using ArtsakhApp.Application.MovableProperties.Models.Responses;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.MovableProperties;
public partial class MovablePropertyService
{
    public async Task<List<MovablePropertyResponse>> GetUserMovablePropertiesAsync(
        GetUserMovablePropertiesQuery query,
        CancellationToken cancellationToken)
    {
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
        var language = query.Language;
        var langCode = LanguageHelper.ToCode(language);

        var movablePropertiesQuery = context.MovableProperties.AsNoTracking();

        var personId = query.LegalPersonId.HasValue ? (Guid?)null : (query.PersonId ?? CurrentPersonId);

        if (query.LegalPersonId.HasValue)
        {
            movablePropertiesQuery = movablePropertiesQuery.Where(b => b.LegalPersonId == query.LegalPersonId.Value);
        }
        else
        {
            movablePropertiesQuery = movablePropertiesQuery.Where(b =>
                 b.PersonId == personId
                 || context.AssetCoOwnerships
                     .Any(a => a.AssetId == b.Id && a.PersonId == personId && a.AssetType == AssetType.MovableProperty)
             );
        }

        var movables = await movablePropertiesQuery
            .OrderByDescending(b => b.Created)
            .Select(b => new
            {
                b.Id,
                PersonId = b.LegalPerson != null
                  ? b.LegalPerson.PersonId
                  : b.PersonId,
                b.Type,
                b.Brand,
                b.BodyType,
                b.ReleaseDate,
                b.VinCode,
                b.RegistrationNumber,
                b.HasCertificateFiles,
                b.HasTechnicalPassportFiles,
                b.VerificationStatus,
                b.Code,
                CoOwners = context.AssetCoOwnerships
                    .Where(a => a.AssetId == b.Id && a.AssetType == AssetType.MovableProperty)
                    .Select(a => new
                    {
                        a.Id,
                        a.PersonId,
                        a.OwnershipPercentage,
                        a.Person.SocialCard,
                        a.Person.PersonTranslations,
                        a.Person.Birthdate
                    }).ToList(),
                IsAttached = query.LegalPersonId.HasValue
                    ? false
                    : (b.PersonId != personId
                        && context.AssetCoOwnerships
                            .Any(a => a.AssetId == b.Id && a.PersonId == personId && a.AssetType == AssetType.MovableProperty))
            })
            .ToListAsync(cancellationToken);

        var ownerIds = movables.Where(b => b.IsAttached).Select(b => b.PersonId).Distinct().ToList();
        var owners = await context.People
           .AsNoTracking()
           .Where(p => ownerIds.Contains(p.Id))
           .Select(p => new
           {
               p.Id,
               p.SocialCard,
               p.PersonTranslations
           })
           .ToDictionaryAsync(
               p => p.Id,
               p => new OwnerResponse
               {
                   Id = p.Id,
                   FullName = TranslationHelper.GetLocalizedValue(p.PersonTranslations, langCode, t => t.FirstName) + " " +
                              TranslationHelper.GetLocalizedValue(p.PersonTranslations, langCode, t => t.LastName) + " " +
                              TranslationHelper.GetLocalizedValue(p.PersonTranslations, langCode, t => t.MiddleName),
                   SocialCard = p.SocialCard
               },
               cancellationToken);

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
            Owner = b.IsAttached && b.PersonId.HasValue && owners.TryGetValue(b.PersonId.Value, out var owner)
                 ? owner!
                 : null!,
            CoOwners = [.. b.CoOwners.Select(co => new OwnerResponse
            {
                Id = co.PersonId,
                FullName = TranslationHelper.GetLocalizedValue(co.PersonTranslations, langCode, t => t.FirstName) + " " +
                   TranslationHelper.GetLocalizedValue(co.PersonTranslations, langCode, t => t.LastName) + " " +
                   TranslationHelper.GetLocalizedValue(co.PersonTranslations, langCode, t => t.MiddleName),
                SocialCard = co.SocialCard,
                OwnershipPercentage = co.OwnershipPercentage,
            })],
            IsAttached = b.IsAttached
        }).ToList();

        return result;
    }
}
