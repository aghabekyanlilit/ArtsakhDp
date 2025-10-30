using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Application.Lands.Models.Queries;
using ArtsakhApp.Application.Lands.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Lands;
public partial class LandService
{
    public async Task<PaginatedList<LandInfoResponse>> GetPaginatedAsync(
       GetPaginatedLandsQuery query,
       CancellationToken cancellationToken)
    {
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
        var language = query.Language;
        var langCode = LanguageHelper.ToCode(language);

        var landsQueryable = BuildLandsQuery(query);

        var assetType = AssetType.Land;

        var queryable = landsQueryable
            .OrderByDescending(l => l.Created)
            .Select(l => new
            {
                Land = l,
                Address = new AddressResponse
                {
                    Id = l.Address.Id,
                    RepublicName = l.Address.Republic.RepublicContents
                        .Where(r => r.Language == language)
                        .Select(r => r.Name)
                        .FirstOrDefault(),
                    ProvinceName = l.Address.Province.ProvinceContents
                        .Where(p => p.Language == language)
                        .Select(p => p.Name)
                        .FirstOrDefault(),
                    CommunityName = l.Address.Community.CommunityContents
                        .Where(c => c.Language == language)
                        .Select(c => c.Name)
                        .FirstOrDefault(),
                    StreetAndNumber = l.Address.StreetAndNumber
                },
                FirstCoOwnerSocialCard = context.AssetCoOwnerships
                    .Where(a => a.AssetId == l.Id && a.AssetType == assetType)
                    .OrderBy(a => a.Created)
                    .Select(a => a.Person.SocialCard)
                    .FirstOrDefault(),
                AdditionalCoOwnerCount = Math.Max(
                    context.AssetCoOwnerships.Count(a => a.AssetId == l.Id && a.AssetType == assetType) - 1, 0)
            })
            .AsNoTracking();

        var list = await queryable
            .PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);

        var result = list.Items.Select(x => new LandInfoResponse
        {
            Id = x.Land.Id,
            Code = x.Land.Code,
            LandType = x.Land.LandType,
            Area = x.Land.Area,
            CertificateNumber = x.Land.CertificateNumber,
            HasCertificateFiles = x.Land.HasCertificateFiles,
            VerificationStatus = x.Land.VerificationStatus,
            Address = x.Address,
            OwnerFullName = x.Land.LegalPerson != null ? x.Land.LegalPerson.Name
                            : TranslationHelper.GetLocalizedValue(x.Land.Person.PersonTranslations, langCode, t => t.FirstName)
                            + " " +
                            TranslationHelper.GetLocalizedValue(x.Land.Person.PersonTranslations, langCode, t => t.LastName),
            FirstCoOwnerSocialCard = x.FirstCoOwnerSocialCard,
            AdditionalCoOwnerCount = x.AdditionalCoOwnerCount
        }).ToList();

        return new PaginatedList<LandInfoResponse>(result, list.TotalCount, query.PageNumber, query.PageSize);
    }
}
