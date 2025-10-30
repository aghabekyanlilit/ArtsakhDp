using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application.MovableProperties.Models.Queries;
using ArtsakhApp.Application.MovableProperties.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.MovableProperties;
public partial class MovablePropertyService
{
    public async Task<List<CoOwnedMovablePropertyResponse>> GetCoOwnedMovablePropertiesAsync(
        GetCoOwnedMovablePropertiesQuery query,
        CancellationToken cancellationToken)
    {
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
        var language = query.Language;
        var langCode = LanguageHelper.ToCode(language);
        var personId = query.PersonId;

        var coOwnedMovableIds = await context.AssetCoOwnerships
            .AsNoTracking()
            .Where(a => a.PersonId == personId && a.AssetType == AssetType.MovableProperty)
            .Select(a => a.AssetId)
            .Distinct()
            .ToListAsync(cancellationToken);

        if (coOwnedMovableIds.Count == 0)
            return [];

        var movables = await context.MovableProperties
            .AsNoTracking()
            .Where(b => coOwnedMovableIds.Contains(b.Id))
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
                OwnerId = b.LegalPersonId ?? b.PersonId,
                OwnerTranslations = b.Person != null ? b.Person.PersonTranslations : null,
                OwnerSocialCard = b.Person != null ? b.Person.SocialCard : null,
                LegalPersonName = b.LegalPerson != null ? b.LegalPerson.Name : null,
                LegalPersonTaxNumber = b.LegalPerson != null ? b.LegalPerson.TaxNumber : null,
                MovablePropertyFiles = b.MovablePropertyFiles.Select(f => new
                {
                    f.FileType,
                    FileMetadata = new
                    {
                        f.FileMetadata.Id,
                        f.FileMetadata.Filename,
                        f.FileMetadata.Path,
                        f.FileMetadata.FileSize,
                        f.FileMetadata.Extenstion
                    }
                }).ToList()
            })
            .ToListAsync(cancellationToken);

        var coOwnersRaw = await context.AssetCoOwnerships
            .AsNoTracking()
            .Where(a => coOwnedMovableIds.Contains(a.AssetId) && a.AssetType == AssetType.MovableProperty)
            .Select(a => new
            {
                a.PersonId,
                a.AssetId,
                a.OwnershipPercentage,
                a.Person.SocialCard,
                a.Person.PersonTranslations
            })
            .ToListAsync(cancellationToken);

        var coOwnersGrouped = coOwnersRaw
            .GroupBy(c => c.AssetId)
            .ToDictionary(
                g => g.Key,
                g => g.Select(a => new CoOwnerResponse
                {
                    Id = a.PersonId,
                    FullName = TranslationHelper.GetLocalizedValue(a.PersonTranslations, langCode, t => t.FirstName) + " " +
                               TranslationHelper.GetLocalizedValue(a.PersonTranslations, langCode, t => t.LastName),
                    SocialCard = a.SocialCard,
                    OwnershipPercentage = a.OwnershipPercentage
                }).ToList()
            );

        return [.. movables.Select(b =>
        {
            var coOwners = coOwnersGrouped.TryGetValue(b.Id, out var value)
                ? [.. value]
                : new List<CoOwnerResponse>();

            return new CoOwnedMovablePropertyResponse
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
                Owner = new OwnerResponse
                {
                    Id = b.OwnerId ?? Guid.Empty,
                    FullName = b.OwnerTranslations != null
                         ? TranslationHelper.GetLocalizedValue(b.OwnerTranslations, langCode, t => t.FirstName) + " " +
                           TranslationHelper.GetLocalizedValue(b.OwnerTranslations, langCode, t => t.LastName)
                         : b.LegalPersonName ?? string.Empty,
                    SocialCard = b.OwnerSocialCard ?? b.LegalPersonTaxNumber ?? string.Empty
                },
                CoOwners = coOwners
            };
        })];
    }
}
