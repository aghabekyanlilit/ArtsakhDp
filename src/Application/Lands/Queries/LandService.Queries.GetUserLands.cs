using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application.Lands.Models.Queries;
using ArtsakhApp.Application.Lands.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Lands;
public partial class LandService
{
    public async Task<List<LandResponse>> GetUserLandsAsync(
      GetUserLandsQuery query,
      CancellationToken cancellationToken)
    {
        var language = query.Language;
        var langCode = LanguageHelper.ToCode(language);
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();

        var landsQuery = context.Lands.AsNoTracking();

        var personId = query.LegalPersonId.HasValue ? (Guid?)null : (query.PersonId ?? CurrentPersonId);

        if (query.LegalPersonId.HasValue)
        {
            landsQuery = landsQuery.Where(b => b.LegalPersonId == query.LegalPersonId.Value);
        }
        else
        {
            landsQuery = landsQuery.Where(b =>
                 b.PersonId == personId
                 || context.AssetCoOwnerships
                     .Any(a => a.AssetId == b.Id && a.PersonId == personId && a.AssetType == AssetType.Land)
             );
        }

        var lands = await landsQuery
            .OrderByDescending(l => l.Created)
            .Select(l => new
            {
                l.Id,
                PersonId = l.LegalPerson != null
                    ? l.LegalPerson.PersonId
                    : l.PersonId,
                l.LandType,
                l.Area,
                l.CertificateNumber,
                l.HasCertificateFiles,
                l.VerificationStatus,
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
                        a.Person.PersonTranslations,
                        a.Person.Birthdate
                    }).ToList(),
                IsAttached = query.LegalPersonId.HasValue
                    ? false
                    : (l.PersonId != personId
                        && context.AssetCoOwnerships
                            .Any(a => a.AssetId == l.Id && a.PersonId == personId && a.AssetType == AssetType.Land))
            })
            .ToListAsync(cancellationToken);

        var ownerIds = lands.Where(b => b.IsAttached).Select(b => b.PersonId).Distinct().ToList();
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
            Owner = l.IsAttached && l.PersonId.HasValue && owners.TryGetValue(l.PersonId.Value, out var owner)
                    ? owner!
                    : null!,
            CoOwners = [.. l.CoOwners.Select(co => new OwnerResponse
            {
               Id = co.PersonId,
               FullName = TranslationHelper.GetLocalizedValue(co.PersonTranslations, langCode, t => t.FirstName) + " " +
                  TranslationHelper.GetLocalizedValue(co.PersonTranslations, langCode, t => t.LastName) + " " +
                  TranslationHelper.GetLocalizedValue(co.PersonTranslations, langCode, t => t.MiddleName),
               SocialCard = co.SocialCard,
               OwnershipPercentage = co.OwnershipPercentage,
            })],
            IsAttached = l.IsAttached
        }).ToList();

        return result;
    }
}
