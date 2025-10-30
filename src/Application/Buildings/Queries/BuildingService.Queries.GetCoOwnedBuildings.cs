using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application.Buildings.Models.Queries;
using ArtsakhApp.Application.Buildings.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Buildings;
public partial class BuildingService
{
    public async Task<List<CoOwnedBuildingResponse>> GetCoOwnedBuildingsAsync(
        GetCoOwnedBuildingsQuery query, CancellationToken cancellationToken)
    {
        var language = query.Language;
        var langCode = LanguageHelper.ToCode(language);

        var personId = query.PersonId;

        var coOwnedBuildingIds = await context.AssetCoOwnerships
            .AsNoTracking()
            .Where(a => a.PersonId == personId && a.AssetType == AssetType.Building)
            .Select(a => a.AssetId)
            .Distinct()
            .ToListAsync(cancellationToken);

        if (coOwnedBuildingIds.Count == 0)
            return [];

        var buildings = await context.Buildings
            .AsNoTracking()
            .Where(b => coOwnedBuildingIds.Contains(b.Id))
            .OrderByDescending(b => b.Created)
            .Select(b => new
            {
                b.Id,
                b.BuildingType,
                b.Area,
                b.CertificateNumber,
                b.HasCertificateFiles,
                b.RegistrationAddressId,
                OwnerId = b.PersonId ?? b.LegalPersonId,
                OwnerTranslations = b.Person != null ? b.Person.PersonTranslations : null,
                OwnerSocialCard = b.Person != null ? b.Person.SocialCard : null,
                LegalPersonName = b.LegalPerson != null ? b.LegalPerson.Name : null,
                LegalPersonTaxNumber = b.LegalPerson != null ? b.LegalPerson.TaxNumber : null,
            })
            .ToListAsync(cancellationToken);

        var addressIds = buildings.Select(b => b.RegistrationAddressId).Distinct().ToList();

        var addresses = await context.Addresses
            .AsNoTracking()
            .Where(a => addressIds.Contains(a.Id))
            .Select(a => new
            {
                a.Id,
                a.StreetAndNumber,
                RepublicName = a.Republic.RepublicContents
                    .Where(rc => rc.Language == language)
                    .Select(rc => rc.Name)
                    .FirstOrDefault(),
                ProvinceName = a.Province.ProvinceContents
                    .Where(pc => pc.Language == language)
                    .Select(pc => pc.Name)
                    .FirstOrDefault(),
                CommunityName = a.Community.CommunityContents
                    .Where(cc => cc.Language == language)
                    .Select(cc => cc.Name)
                    .FirstOrDefault()
            })
            .ToListAsync(cancellationToken);

        var coOwnersRaw = await context.AssetCoOwnerships
            .AsNoTracking()
            .Where(a => coOwnedBuildingIds.Contains(a.AssetId) && a.AssetType == AssetType.Building)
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

        return [.. buildings.Select(b =>
        {
            var address = addresses.FirstOrDefault(a => a.Id == b.RegistrationAddressId);

            return new CoOwnedBuildingResponse
            {
                Id = b.Id,
                BuildingType = b.BuildingType,
                Area = b.Area,
                CertificateNumber = b.CertificateNumber,
                HasCertificateFiles = b.HasCertificateFiles,
                Address = address == null ? null : new AddressResponse
                {
                    Id = address.Id,
                    StreetAndNumber = address.StreetAndNumber,
                    RepublicName = address.RepublicName,
                    ProvinceName = address.ProvinceName,
                    CommunityName = address.CommunityName
                },
                Owner = new OwnerResponse
                {
                    Id = b.OwnerId ?? Guid.Empty,
                    FullName = b.OwnerTranslations != null
                        ? TranslationHelper.GetLocalizedValue(b.OwnerTranslations, langCode, t => t.FirstName) + " " +
                          TranslationHelper.GetLocalizedValue(b.OwnerTranslations, langCode, t => t.LastName)
                        : b.LegalPersonName ?? string.Empty,
                    SocialCard = b.OwnerSocialCard ?? b.LegalPersonTaxNumber ?? string.Empty
                },
                CoOwners = coOwnersGrouped.TryGetValue(b.Id, out var value) ? value : []
            };
        })];
    }
}
