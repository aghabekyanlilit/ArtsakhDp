using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Helpers.Translation;
using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application.Buildings.Models.Responses;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Buildings;
public partial class BuildingService
{
    public async Task<BuildingDetailResponse> GetByIdAsync(Guid id, Language language, CancellationToken cancellationToken)
    {
        await permissionCheckerService.EnsureCanViewAssetAsync(id, AssetType.Building, cancellationToken);

        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
        var langCode = LanguageHelper.ToCode(language);

        var buildingData = await context.Buildings
           .AsNoTracking()
           .Where(b => b.Id == id)
           .Select(b => new
           {
               b.Id,
               b.Code,
               b.BuildingType,
               b.Area,
               b.CertificateNumber,
               b.HasCertificateFiles,
               b.VerificationStatus,
               PersonOwnerTranslations = b.Person != null ? b.Person.PersonTranslations : b.LegalPerson.Person.PersonTranslations,
               PersonOwnerSocialCard = b.Person != null ? b.Person.SocialCard : b.LegalPerson.Person.SocialCard,

               LegalPersonOwnerName = b.LegalPerson != null ? b.LegalPerson.Name : null,
               LegalPersonOwnerCode = b.LegalPerson != null ? b.LegalPerson.TaxNumber : null,
               Address = new
               {
                   b.RegistrationAddress.Id,
                   b.RegistrationAddress.RepublicId,
                   b.RegistrationAddress.ProvinceId,
                   b.RegistrationAddress.CommunityId,
                   b.RegistrationAddress.StreetAndNumber,
                   RepublicName = b.RegistrationAddress.Republic.RepublicContents
                       .Where(r => r.Language == language)
                       .Select(r => r.Name)
                       .FirstOrDefault(),
                   ProvinceName = b.RegistrationAddress.Province.ProvinceContents
                       .Where(p => p.Language == language)
                       .Select(p => p.Name)
                       .FirstOrDefault(),
                   CommunityName = b.RegistrationAddress.Community.CommunityContents
                       .Where(c => c.Language == language)
                       .Select(c => c.Name)
                       .FirstOrDefault()
               }
           })
           .FirstOrDefaultAsync(cancellationToken)
           ?? throw new NotFoundException(nameof(Building));

        var coOwnersData = await context.AssetCoOwnerships
            .AsNoTracking()
            .Where(a => a.AssetId == id && a.AssetType == AssetType.Building)
            .Include(a => a.Person)
                .ThenInclude(p => p.PersonTranslations)
            .Include(a => a.Person)
                .ThenInclude(p => p.User)
            .ToListAsync(cancellationToken);

        var coOwners = coOwnersData.Select(a => new CoOwnerDetailResponse
        {
            Id = a.PersonId,
            FullName = TranslationHelper.GetFullName(a.Person.PersonTranslations, langCode, true),
            SocialCard = a.Person.SocialCard,
            OwnershipPercentage = a.OwnershipPercentage,
            Birthdate = a.Person.Birthdate,
            IsRegistered = a.Person.User != null
        }).ToList();

        string? ownerFullName = null;
        string? ownerSocialCard = null;

        if (buildingData.PersonOwnerTranslations != null)
        {
            ownerFullName = TranslationHelper.GetFullName(buildingData.PersonOwnerTranslations, langCode);
            ownerSocialCard = buildingData.PersonOwnerSocialCard;
        }

        if (buildingData.LegalPersonOwnerName != null)
        {
            ownerFullName += buildingData.LegalPersonOwnerCode != null
                    ? $" ({buildingData.LegalPersonOwnerName} - {buildingData.LegalPersonOwnerCode})"
                    : $" ({buildingData.LegalPersonOwnerName})";
        }

        var buildingResponse = new BuildingDetailResponse
        {
            Id = buildingData.Id,
            Code = buildingData.Code,
            BuildingType = buildingData.BuildingType,
            Area = buildingData.Area,
            CertificateNumber = buildingData.CertificateNumber,
            HasCertificateFiles = buildingData.HasCertificateFiles,
            VerificationStatus = buildingData.VerificationStatus,
            Owner = new OwnerResponse
            {
                FullName = ownerFullName!,
                SocialCard = ownerSocialCard!
            },
            Address = new AddressResponse
            {
                Id = buildingData.Address.Id,
                RepublicId = buildingData.Address.RepublicId,
                ProvinceId = buildingData.Address.ProvinceId,
                CommunityId = buildingData.Address.CommunityId,
                StreetAndNumber = buildingData.Address.StreetAndNumber,
                RepublicName = buildingData.Address.RepublicName,
                ProvinceName = buildingData.Address.ProvinceName,
                CommunityName = buildingData.Address.CommunityName
            },
            CoOwners = coOwners
        };

        return buildingResponse;
    }
}
