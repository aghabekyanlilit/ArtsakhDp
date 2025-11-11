using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application.Buildings.Models.Queries;
using ArtsakhApp.Application.Buildings.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Buildings;
public partial class BuildingService
{
    public async Task<List<BuildingResponse>> GetUserBuildingsAsync(
        GetUserBuildingsQuery query,
        CancellationToken cancellationToken)
    {
        var language = query.Language;
        var langCode = LanguageHelper.ToCode(language);

        var buildingsQuery = context.Buildings.AsNoTracking();

        var personId = query.LegalPersonId.HasValue ? (Guid?)null : (query.PersonId ?? CurrentPersonId);

        if (query.LegalPersonId.HasValue)
        {
            buildingsQuery = buildingsQuery.Where(b => b.LegalPersonId == query.LegalPersonId.Value);
        }
        else
        {
            buildingsQuery = buildingsQuery.Where(b =>
                 b.PersonId == personId
                 || context.AssetCoOwnerships
                     .Any(a => a.AssetId == b.Id && a.PersonId == personId && a.AssetType == AssetType.Building)
             );
        }

        var buildings = await buildingsQuery
            .OrderByDescending(b => b.Created)
            .Select(b => new
            {
                b.Id,
                PersonId = b.LegalPerson != null
                    ? b.LegalPerson.PersonId
                    : b.PersonId,
                b.BuildingType,
                b.Area,
                b.CertificateNumber,
                b.HasCertificateFiles,
                b.RegistrationAddressId,
                b.VerificationStatus,
                b.Code,
                IsAttached = query.LegalPersonId.HasValue
                    ? false
                    : (b.PersonId != personId
                        && context.AssetCoOwnerships
                            .Any(a => a.AssetId == b.Id && a.PersonId == personId && a.AssetType == AssetType.Building))
            })
            .ToListAsync(cancellationToken);

        var addressIds = buildings.Select(b => b.RegistrationAddressId).Distinct().ToList();
        var buildingIds = buildings.Select(b => b.Id).ToList();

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
            .Where(a => buildingIds.Contains(a.AssetId) && a.AssetType == AssetType.Building)
            .Select(a => new
            {
                a.Id,
                a.PersonId,
                a.AssetId,
                a.OwnershipPercentage,
                a.Person.SocialCard,
                a.Person.PersonTranslations,
                a.Person.Birthdate
            })
            .ToListAsync(cancellationToken);

        var coOwnersGrouped = coOwnersRaw
            .GroupBy(c => c.AssetId)
            .ToDictionary(g => g.Key, g => g.Select(a => new OwnerResponse
            {
                Id = a.PersonId,
                FullName = TranslationHelper.GetLocalizedValue(a.PersonTranslations, langCode, t => t.FirstName) + " " +
                       TranslationHelper.GetLocalizedValue(a.PersonTranslations, langCode, t => t.LastName) + " " +
                       TranslationHelper.GetLocalizedValue(a.PersonTranslations, langCode, t => t.MiddleName),
                SocialCard = a.SocialCard,
                OwnershipPercentage = a.OwnershipPercentage,
            }).ToList());

        var ownerIds = buildings.Where(b => b.IsAttached).Select(b => b.PersonId).Distinct().ToList();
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

        var result = buildings.Select(b =>
        {
            var address = addresses.FirstOrDefault(a => a.Id == b.RegistrationAddressId);

            return new BuildingResponse
            {
                Id = b.Id,
                BuildingType = b.BuildingType,
                Area = b.Area,
                CertificateNumber = b.CertificateNumber,
                HasCertificateFiles = b.HasCertificateFiles,
                VerificationStatus = b.VerificationStatus,
                Code = b.Code,
                Address = address == null ? null : new AddressResponse
                {
                    Id = address.Id,
                    StreetAndNumber = address.StreetAndNumber,
                    RepublicName = address.RepublicName,
                    ProvinceName = address.ProvinceName,
                    CommunityName = address.CommunityName
                },
                Owner = b.IsAttached && b.PersonId.HasValue && owners.TryGetValue(b.PersonId.Value, out var owner)
                    ? owner!
                    : null!,
                CoOwners = coOwnersGrouped.TryGetValue(b.Id, out List<OwnerResponse>? value) ? value : [],
                IsAttached = b.IsAttached
            };
        }).ToList();

        return result;
    }
}
