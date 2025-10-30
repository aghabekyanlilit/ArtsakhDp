using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application.LegalPeople.Models.Queries;
using ArtsakhApp.Application.LegalPeople.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.LegalPeople;
public partial class LegalPersonService
{
    public async Task<List<CoOwnedLegalPersonResponse>> GetCoOwnedLegalPeopleAsync(
        GetCoOwnedLegalPeopleQuery query,
        CancellationToken cancellationToken)
    {
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
        var language = query.Language;
        var langCode = LanguageHelper.ToCode(language);
        var personId = query.PersonId;

        var coOwnedLegalIds = await context.AssetCoOwnerships
            .AsNoTracking()
            .Where(a => a.PersonId == personId && a.AssetType == AssetType.LegalPerson)
            .Select(a => a.AssetId)
            .Distinct()
            .ToListAsync(cancellationToken);

        if (coOwnedLegalIds.Count == 0)
            return [];

        var legalPeopleData = await context.LegalPeople
            .AsNoTracking()
            .Where(b => coOwnedLegalIds.Contains(b.Id))
            .OrderByDescending(b => b.Created)
            .Select(b => new
            {
                b.Id,
                b.Name,
                b.TaxNumber,
                b.OrganizationType,
                b.RegistrationNumber,
                b.RegistrationDate,
                b.OwnershipPercentage,
                b.LastYearTurnover,
                b.AssetsValue,
                b.BusinessEstimatedValue,
                b.HasCertificateFiles,
                b.HasRegistryExtractFiles,
                b.VerificationStatus,
                OwnerId = b.PersonId,
                OwnerTranslations = b.Person.PersonTranslations,
                OwnerSocialCard = b.Person.SocialCard,
                Address = new
                {
                    b.Address.Id,
                    RepublicName = b.Address.Republic.RepublicContents
                        .Where(r => r.Language == language)
                        .Select(r => r.Name)
                        .FirstOrDefault(),
                    ProvinceName = b.Address.Province.ProvinceContents
                        .Where(p => p.Language == language)
                        .Select(p => p.Name)
                        .FirstOrDefault(),
                    CommunityName = b.Address.Community.CommunityContents
                        .Where(c => c.Language == language)
                        .Select(c => c.Name)
                        .FirstOrDefault(),
                    b.Address.StreetAndNumber
                },
                LegalPersonFiles = b.LegalPersonFiles.Select(f => new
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
            .Where(a => coOwnedLegalIds.Contains(a.AssetId) && a.AssetType == AssetType.LegalPerson)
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

        return [.. legalPeopleData.Select(b =>
        {
            var coOwners = coOwnersGrouped.TryGetValue(b.Id, out var value)
                ? value.ToList()
                : [];

            return new CoOwnedLegalPersonResponse
            {
                Id = b.Id,
                Name = b.Name,
                TaxNumber = b.TaxNumber,
                OrganizationType = b.OrganizationType,
                RegistrationNumber = b.RegistrationNumber,
                RegistrationDate = b.RegistrationDate,
                OwnershipPercentage = b.OwnershipPercentage,
                LastYearTurnover = b.LastYearTurnover,
                AssetsValue = b.AssetsValue,
                BusinessEstimatedValue = b.BusinessEstimatedValue,
                HasCertificateFiles = b.HasCertificateFiles,
                HasRegistryExtractFiles = b.HasRegistryExtractFiles,
                VerificationStatus = b.VerificationStatus,
                Address = new AddressResponse
                {
                    Id = b.Address.Id,
                    RepublicName = b.Address.RepublicName,
                    ProvinceName = b.Address.ProvinceName,
                    CommunityName = b.Address.CommunityName,
                    StreetAndNumber = b.Address.StreetAndNumber
                },
                Owner = new OwnerResponse
                {
                    Id = b.OwnerId,
                    FullName = TranslationHelper.GetLocalizedValue(b.OwnerTranslations, langCode, t => t.FirstName) + " " +
                               TranslationHelper.GetLocalizedValue(b.OwnerTranslations, langCode, t => t.LastName),
                    SocialCard = b.OwnerSocialCard
                },
                CoOwners = coOwners
            };
        })];
    }
}
