using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application.Lands.Models.Queries;
using ArtsakhApp.Application.Lands.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Lands;
public partial class LandService
{
    public async Task<List<CoOwnedLandResponse>> GetCoOwnedLandsAsync(
        GetCoOwnedLandsQuery query,
        CancellationToken cancellationToken)
    {
        var language = query.Language;
        var langCode = LanguageHelper.ToCode(language);
        var personId = query.PersonId;

        var coOwnedLandIds = await context.AssetCoOwnerships
            .AsNoTracking()
            .Where(a => a.PersonId == personId && a.AssetType == AssetType.Land)
            .Select(a => a.AssetId)
            .Distinct()
            .ToListAsync(cancellationToken);

        if (coOwnedLandIds.Count == 0)
            return [];

        var lands = await context.Lands
            .AsNoTracking()
            .Where(l => coOwnedLandIds.Contains(l.Id))
            .OrderByDescending(l => l.Created)
            .Select(l => new
            {
                l.Id,
                l.LandType,
                l.Area,
                l.CertificateNumber,
                l.HasCertificateFiles,
                l.VerificationStatus,
                OwnerId = l.PersonId,
                OwnerTranslations = l.Person != null ? l.Person.PersonTranslations : null,
                OwnerSocialCard = l.Person != null ? l.Person.SocialCard : null,
                LegalPersonName = l.LegalPerson != null ? l.LegalPerson.Name : null,
                LegalPersonTaxNumber = l.LegalPerson != null ? l.LegalPerson.TaxNumber : null,
                Address = new
                {
                    l.Address.Id,
                    l.Address.StreetAndNumber,
                    l.Address.Republic.RepublicContents,
                    l.Address.Province.ProvinceContents,
                    l.Address.Community.CommunityContents
                }
            })
            .ToListAsync(cancellationToken);

        var coOwnersRaw = await context.AssetCoOwnerships
            .AsNoTracking()
            .Where(a => coOwnedLandIds.Contains(a.AssetId) && a.AssetType == AssetType.Land)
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

        return [.. lands.Select(l =>
       {
           var coOwners = coOwnersGrouped.TryGetValue(l.Id, out var value)
               ? value.Where(co => co.Id != l.OwnerId).ToList()
               : [];

           return new CoOwnedLandResponse
           {
               Id = l.Id,
               LandType = l.LandType,
               Area = l.Area,
               CertificateNumber = l.CertificateNumber,
               HasCertificateFiles = l.HasCertificateFiles,
               VerificationStatus = l.VerificationStatus,
               Address = new AddressResponse
               {
                   Id = l.Address.Id,
                   StreetAndNumber = l.Address.StreetAndNumber,
                   RepublicName = l.Address.RepublicContents.FirstOrDefault(r => r.Language == language)?.Name ?? "",
                   ProvinceName = l.Address.ProvinceContents.FirstOrDefault(p => p.Language == language)?.Name ?? "",
                   CommunityName = l.Address.CommunityContents.FirstOrDefault(c => c.Language == language)?.Name ?? ""
               },
               Owner = new OwnerResponse
               {
                   Id = l.OwnerId ?? Guid.Empty,
                   FullName = l.OwnerTranslations != null
                       ? TranslationHelper.GetLocalizedValue(l.OwnerTranslations, langCode, t => t.FirstName) + " " +
                         TranslationHelper.GetLocalizedValue(l.OwnerTranslations, langCode, t => t.LastName)
                       : l.LegalPersonName ?? string.Empty,
                   SocialCard = l.OwnerSocialCard ?? l.LegalPersonTaxNumber ?? string.Empty
               },
               CoOwners = coOwners
           };
       })];
    }
}
