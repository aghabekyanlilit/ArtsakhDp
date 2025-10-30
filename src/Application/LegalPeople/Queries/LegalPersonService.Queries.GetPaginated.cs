using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Application.LegalPeople.Models.Queries;
using ArtsakhApp.Application.LegalPeople.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.LegalPeople;
public partial class LegalPersonService
{
    public async Task<PaginatedList<LegalPersonInfoResponse>> GetPaginatedAsync(
        GetPaginatedLegalPeopleQuery query,
        CancellationToken cancellationToken)
    {
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
        var language = query.Language;
        var langCode = LanguageHelper.ToCode(language);

        var legalPeopleQueryable = BuildLegalPeopleQuery(query);

        var assetType = AssetType.LegalPerson;

        var queryable = legalPeopleQueryable
            .OrderByDescending(b => b.Created)
            .Select(x => new
            {
                LegalPerson = x,
                Address = new AddressResponse
                {
                    Id = x.Address.Id,
                    RepublicName = x.Address.Republic.RepublicContents
                        .Where(r => r.Language == language)
                        .Select(r => r.Name)
                        .FirstOrDefault(),
                    ProvinceName = x.Address.Province.ProvinceContents
                        .Where(p => p.Language == language)
                        .Select(p => p.Name)
                        .FirstOrDefault(),
                    CommunityName = x.Address.Community.CommunityContents
                        .Where(c => c.Language == language)
                        .Select(c => c.Name)
                        .FirstOrDefault(),
                    StreetAndNumber = x.Address.StreetAndNumber
                },
                FirstCoOwnerSocialCard = context.AssetCoOwnerships
                    .Where(a => a.AssetId == x.Id && a.AssetType == assetType)
                    .OrderBy(a => a.Created)
                    .Select(a => a.Person.SocialCard)
                    .FirstOrDefault(),
                AdditionalCoOwnerCount = Math.Max(
                    context.AssetCoOwnerships.Count(a => a.AssetId == x.Id && a.AssetType == assetType) - 1, 0)
            })
            .AsNoTracking();

        var list = await queryable.PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);

        var result = list.Items.Select(x => new LegalPersonInfoResponse
        {
            Id = x.LegalPerson.Id,
            Code = x.LegalPerson.Code,
            Name = x.LegalPerson.Name,
            TaxNumber = x.LegalPerson.TaxNumber,
            OrganizationType = x.LegalPerson.OrganizationType,
            RegistrationNumber = x.LegalPerson.RegistrationNumber,
            RegistrationDate = x.LegalPerson.RegistrationDate,
            OwnershipPercentage = x.LegalPerson.OwnershipPercentage,
            LastYearTurnover = x.LegalPerson.LastYearTurnover,
            AssetsValue = x.LegalPerson.AssetsValue,
            BusinessEstimatedValue = x.LegalPerson.BusinessEstimatedValue,
            VerificationStatus = x.LegalPerson.VerificationStatus,
            HasCertificateFiles = x.LegalPerson.HasCertificateFiles,
            HasRegistryExtractFiles = x.LegalPerson.HasRegistryExtractFiles,
            Address = x.Address,
            OwnerFullName = TranslationHelper.GetLocalizedValue(x.LegalPerson.Person.PersonTranslations, langCode, t => t.FirstName)
                            + " " +
                            TranslationHelper.GetLocalizedValue(x.LegalPerson.Person.PersonTranslations, langCode, t => t.LastName),
            FirstCoOwnerSocialCard = x.FirstCoOwnerSocialCard,
            AdditionalCoOwnerCount = x.AdditionalCoOwnerCount,
        }).ToList();

        return new PaginatedList<LegalPersonInfoResponse>(result, list.TotalCount, query.PageNumber, query.PageSize);
    }
}
