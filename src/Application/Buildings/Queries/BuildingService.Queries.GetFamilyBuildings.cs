using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application.Buildings.Models.Queries;
using ArtsakhApp.Application.Buildings.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Buildings;
public partial class BuildingService
{
    public async Task<List<BuildingResponse>> GetFamilyBuildingsAsync(
       GetFamilyBuildingsQuery query,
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

        var buildings = await context.Buildings
            .AsNoTracking()
            .Where(b => b.PersonId != null && familyIds.Contains((Guid)b.PersonId))
            .OrderByDescending(b => b.Created)
            .Select(b => new
            {
                b.Id,
                b.BuildingType,
                b.Area,
                b.CertificateNumber,
                b.HasCertificateFiles,
                b.VerificationStatus,
                b.Person.PersonTranslations,
                b.Person.SocialCard,
                b.Code,
                RegistrationAddress = new
                {
                    b.RegistrationAddress.Id,
                    b.RegistrationAddress.Republic.RepublicContents,
                    b.RegistrationAddress.Province.ProvinceContents,
                    b.RegistrationAddress.Community.CommunityContents,
                    b.RegistrationAddress.StreetAndNumber
                },
                CoOwners = context.AssetCoOwnerships
                    .Where(a => a.AssetId == b.Id && a.AssetType == AssetType.Building)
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

        var result = buildings.Select(b => new BuildingResponse
        {
            Id = b.Id,
            BuildingType = b.BuildingType,
            Area = b.Area,
            CertificateNumber = b.CertificateNumber,
            HasCertificateFiles = b.HasCertificateFiles,
            VerificationStatus = b.VerificationStatus,
            Code = b.Code,
            Address = new AddressResponse
            {
                Id = b.RegistrationAddress.Id,
                RepublicName = b.RegistrationAddress.RepublicContents.FirstOrDefault(r => r.Language == language)?.Name ?? "",
                ProvinceName = b.RegistrationAddress.ProvinceContents.FirstOrDefault(p => p.Language == language)?.Name ?? "",
                CommunityName = b.RegistrationAddress.CommunityContents.FirstOrDefault(c => c.Language == language)?.Name ?? "",
                StreetAndNumber = b.RegistrationAddress.StreetAndNumber
            },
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
