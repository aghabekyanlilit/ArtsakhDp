using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application.Lands.Models.Queries;
using ArtsakhApp.Application.Lands.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Lands;
public partial class LandService
{
    public async Task<List<LandResponse>> GetFamilyLandsAsync(
        GetFamilyLandsQuery query, 
        CancellationToken cancellationToken)
    {
        var language = query.Language;
        var langCode = LanguageHelper.ToCode(language);

        var familyIds = await context.PersonRelationships
               .AsNoTracking()
               .Where(r => r.FromPersonId == query.HeadPersonId)
               .Select(r => r.ToPersonId)
               .ToListAsync(cancellationToken);

        familyIds.Add(query.HeadPersonId);

        var lands = await context.Lands
            .AsNoTracking()
            .Where(b => b.PersonId != null && familyIds.Contains((Guid)b.PersonId))
            .OrderByDescending(l => l.Created)
            .Select(l => new
            {
                l.Id,
                l.LandType,
                l.Area,
                l.CertificateNumber,
                l.HasCertificateFiles,
                l.VerificationStatus,
                l.Person.PersonTranslations,
                l.Person.SocialCard,
                l.Code,
                Address = new
                {
                    l.Address.Id,
                    l.Address.Republic.RepublicContents,
                    l.Address.Province.ProvinceContents,
                    l.Address.Community.CommunityContents,
                    l.Address.StreetAndNumber
                },
                CoOwners = context.AssetCoOwnerships
                    .Where(a => a.AssetId == l.Id && a.AssetType == AssetType.Land)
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

        var result = lands.Select(l => new LandResponse
        {
            Id = l.Id,
            LandType = l.LandType,
            Area = l.Area,
            CertificateNumber = l.CertificateNumber,
            HasCertificateFiles = l.HasCertificateFiles,
            VerificationStatus = l.VerificationStatus,
            Code = l.Code,
            Address = new AddressResponse
            {
                Id = l.Address.Id,
                RepublicName = l.Address.RepublicContents.FirstOrDefault(r => r.Language == language)?.Name ?? "",
                ProvinceName = l.Address.ProvinceContents.FirstOrDefault(p => p.Language == language)?.Name ?? "",
                CommunityName = l.Address.CommunityContents.FirstOrDefault(c => c.Language == language)?.Name ?? "",
                StreetAndNumber = l.Address.StreetAndNumber
            },
            Owner = new OwnerResponse
            {
                FullName = TranslationHelper.GetLocalizedValue(l.PersonTranslations, langCode, t => t.FirstName) + " " +
                           TranslationHelper.GetLocalizedValue(l.PersonTranslations, langCode, t => t.LastName),
                SocialCard = l.SocialCard
            },
            CoOwners = [.. l.CoOwners.Select(co => new CoOwnerResponse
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
