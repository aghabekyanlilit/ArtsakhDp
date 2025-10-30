using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application.LegalPeople.Models.Queries;
using ArtsakhApp.Application.LegalPeople.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.LegalPeople;
public partial class LegalPersonService
{
    public async Task<List<LegalPersonResponse>> GetUserLegalPeopleAsync(GetUserLegalPeopleQuery query, CancellationToken cancellationToken)
    {
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
        var language = query.Language;
        var langCode = LanguageHelper.ToCode(language);
        var currentPersonId = query.PersonId ?? CurrentPersonId;

        var legalPeopleData = await context.LegalPeople
            .AsNoTracking()
            .Where(b => b.PersonId == currentPersonId
                || context.AssetCoOwnerships
                .Any(a => a.AssetId == b.Id && a.PersonId == currentPersonId && a.AssetType == AssetType.LegalPerson))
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
                b.Code,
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
                }).ToList(),
                CoOwners = context.AssetCoOwnerships
                    .Where(a => a.AssetId == b.Id && a.AssetType == AssetType.LegalPerson)
                    .Select(a => new
                    {
                        a.Id,
                        a.PersonId,
                        a.OwnershipPercentage,
                        a.Person.SocialCard,
                        a.Person.PersonTranslations,
                        a.Person.Birthdate
                    }).ToList(),
                IsAttached = b.PersonId != currentPersonId
                        && context.AssetCoOwnerships
                            .Any(a => a.AssetId == b.Id && a.PersonId == currentPersonId && a.AssetType == AssetType.LegalPerson)
            })
            .ToListAsync(cancellationToken);

        var result = legalPeopleData.Select(b => new LegalPersonResponse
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
            Code = b.Code,
            Address = new AddressResponse
            {
                Id = b.Address.Id,
                RepublicName = b.Address.RepublicName,
                ProvinceName = b.Address.ProvinceName,
                CommunityName = b.Address.CommunityName,
                StreetAndNumber = b.Address.StreetAndNumber
            },
            CoOwners = [.. b.CoOwners.Select(co => new CoOwnerResponse
            {
                Id = co.PersonId,
                FullName = TranslationHelper.GetLocalizedValue(co.PersonTranslations, langCode, t => t.FirstName) + " " +
                   TranslationHelper.GetLocalizedValue(co.PersonTranslations, langCode, t => t.LastName) + " " +
                   TranslationHelper.GetLocalizedValue(co.PersonTranslations, langCode, t => t.MiddleName),
                SocialCard = co.SocialCard,
                OwnershipPercentage = co.OwnershipPercentage,
                Birthdate = co.Birthdate
            })],
            IsAttached = b.IsAttached
        }).ToList();

        return result;
    }
}
