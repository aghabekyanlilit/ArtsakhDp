using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Application.Buildings.Models.Queries;
using ArtsakhApp.Application.Buildings.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Buildings;
public partial class BuildingService
{
    public async Task<PaginatedList<BuildingInfoResponse>> GetPaginatedAsync(
        GetPaginatedBuildingsQuery query,
        CancellationToken cancellationToken)
    {
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
        var language = query.Language;
        var langCode = LanguageHelper.ToCode(language);

        var buildingsQueryable = BuildBuildingsQuery(query);

        var assetType = AssetType.Building;

        var queryable = buildingsQueryable
            .OrderByDescending(b => b.Created)
            .Select(x => new
            {
                Building = x,
                Address = new AddressResponse
                {
                    Id = x.RegistrationAddress.Id,
                    RepublicName = x.RegistrationAddress.Republic.RepublicContents
                        .Where(r => r.Language == language)
                        .Select(r => r.Name)
                        .FirstOrDefault(),
                    ProvinceName = x.RegistrationAddress.Province.ProvinceContents
                        .Where(p => p.Language == language)
                        .Select(p => p.Name)
                        .FirstOrDefault(),
                    CommunityName = x.RegistrationAddress.Community.CommunityContents
                        .Where(c => c.Language == language)
                        .Select(c => c.Name)
                        .FirstOrDefault(),
                    StreetAndNumber = x.RegistrationAddress.StreetAndNumber
                },
                FirstCoOwnerSocialCard = context.AssetCoOwnerships
                    .Where(a => a.AssetId == x.Id && a.AssetType == assetType)
                    .OrderBy(a => a.Created)
                    .Select(a => a.Person.SocialCard)
                    .FirstOrDefault(),

                AdditionalCoOwnerCount = Math.Max(
                    context.AssetCoOwnerships.Count(a => a.AssetId == x.Id && a.AssetType == assetType) - 1, 0),
            })
            .AsNoTracking();

        var list = await queryable
            .PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);

        var result = list.Items.Select(x => new BuildingInfoResponse
        {
            Id = x.Building.Id,
            Code = x.Building.Code,
            BuildingType = x.Building.BuildingType,
            Area = x.Building.Area,
            CertificateNumber = x.Building.CertificateNumber,
            HasCertificateFiles = x.Building.HasCertificateFiles,
            VerificationStatus = x.Building.VerificationStatus,
            Address = x.Address,
            OwnerFullName = x.Building.LegalPerson != null ? x.Building.LegalPerson.Name
                            : TranslationHelper.GetLocalizedValue(x.Building.Person.PersonTranslations, langCode, t => t.FirstName)
                            + " " +
                            TranslationHelper.GetLocalizedValue(x.Building.Person.PersonTranslations, langCode, t => t.LastName),
            FirstCoOwnerSocialCard = x.FirstCoOwnerSocialCard,
            AdditionalCoOwnerCount = x.AdditionalCoOwnerCount
        }).ToList();

        return new PaginatedList<BuildingInfoResponse>(result, list.TotalCount, query.PageNumber, query.PageSize);
    }
}
