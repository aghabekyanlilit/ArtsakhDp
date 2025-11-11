using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application.LegalPeople.Models.Responses;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.LegalPeople;
public partial class LegalPersonService
{
    public async Task<LegalPersonResponse> GetByIdAsync(Guid id, Language language, CancellationToken cancellationToken)
    {
        await permissionCheckerService.EnsureCanViewAssetAsync(id, AssetType.LegalPerson, cancellationToken);

        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
        var langCode = LanguageHelper.ToCode(language);

        var legalPerson = await context.LegalPeople
            .AsNoTracking()
            .Where(lp => lp.Id == id)
            .Select(lp => new
            {
                lp.Id,
                lp.Name,
                lp.TaxNumber,
                lp.OrganizationType,
                lp.RegistrationNumber,
                lp.RegistrationDate,
                lp.OwnershipPercentage,
                lp.LastYearTurnover,
                lp.AssetsValue,
                lp.BusinessEstimatedValue,
                lp.HasCertificateFiles,
                lp.HasRegistryExtractFiles,
                lp.VerificationStatus,
                OwnerTranslations = lp.Person.PersonTranslations,
                OwnerSocialCard = lp.Person.SocialCard,
                Address = lp.Address == null ? null : new AddressResponse
                {
                    Id = lp.AddressId,
                    RepublicId = lp.Address.RepublicId,
                    ProvinceId = lp.Address.ProvinceId,
                    CommunityId = lp.Address.CommunityId,
                    StreetAndNumber = lp.Address.StreetAndNumber,
                    RepublicName = lp.Address.Republic.RepublicContents
                        .Where(r => r.Language == language)
                        .Select(r => r.Name)
                        .FirstOrDefault(),

                    ProvinceName = lp.Address.Province.ProvinceContents
                        .Where(p => p.Language == language)
                        .Select(p => p.Name)
                        .FirstOrDefault(),

                    CommunityName = lp.Address.Community.CommunityContents
                        .Where(c => c.Language == language)
                        .Select(c => c.Name)
                        .FirstOrDefault(),
                }
            })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException(nameof(LegalPerson));

        var coOwnersData = await context.AssetCoOwnerships
           .AsNoTracking()
           .Where(a => a.AssetId == id && a.AssetType == AssetType.LegalPerson)
           .Include(a => a.Person)
               .ThenInclude(p => p.PersonTranslations)
           .ToListAsync(cancellationToken);

        var coOwners = coOwnersData.Select(a => new OwnerResponse
        {
            Id = a.PersonId,
            FullName = TranslationHelper.GetLocalizedValue(a.Person.PersonTranslations, langCode, t => t.FirstName) + " " +
                       TranslationHelper.GetLocalizedValue(a.Person.PersonTranslations, langCode, t => t.LastName),
            SocialCard = a.Person.SocialCard,
            OwnershipPercentage = a.OwnershipPercentage
        }).ToList();

        return new LegalPersonResponse
        {
            Id = legalPerson.Id,
            Name = legalPerson.Name,
            TaxNumber = legalPerson.TaxNumber,
            OrganizationType = legalPerson.OrganizationType,
            RegistrationNumber = legalPerson.RegistrationNumber,
            RegistrationDate = legalPerson.RegistrationDate,
            OwnershipPercentage = legalPerson.OwnershipPercentage,
            LastYearTurnover = legalPerson.LastYearTurnover,
            AssetsValue = legalPerson.AssetsValue,
            BusinessEstimatedValue = legalPerson.BusinessEstimatedValue,
            Address = legalPerson.Address,
            HasCertificateFiles = legalPerson.HasCertificateFiles,
            HasRegistryExtractFiles = legalPerson.HasRegistryExtractFiles,
            VerificationStatus = legalPerson.VerificationStatus,
            Owner = new OwnerResponse
            {
                FullName = TranslationHelper.GetLocalizedValue(legalPerson.OwnerTranslations, langCode, t => t.FirstName)
                            + " " +
                           TranslationHelper.GetLocalizedValue(legalPerson.OwnerTranslations, langCode, t => t.LastName),
                SocialCard = legalPerson.OwnerSocialCard,
                OwnershipPercentage = legalPerson.OwnershipPercentage
            },
            CoOwners = coOwners,
        };
    }
}
