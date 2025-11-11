using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application.Lands.Models.Responses;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Lands;
public partial class LandService
{
    public async Task<LandResponse> GetByIdAsync(Guid id, Language language, CancellationToken cancellationToken)
    {
        await permissionCheckerService.EnsureCanViewAssetAsync(id, AssetType.Land, cancellationToken);

        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();

        var langCode = LanguageHelper.ToCode(language);

        var landData = await context.Lands
           .AsNoTracking()
           .Where(l => l.Id == id)
           .Select(l => new
           {
               l.Id,
               l.LandType,
               l.Area,
               l.CertificateNumber,
               l.HasCertificateFiles,
               l.VerificationStatus,
               PersonOwnerTranslations = l.Person != null ? l.Person.PersonTranslations : l.LegalPerson.Person.PersonTranslations,
               PersonOwnerSocialCard = l.Person != null ? l.Person.SocialCard : l.LegalPerson.Person.SocialCard,

               LegalPersonOwnerName = l.LegalPerson != null ? l.LegalPerson.Name : null,
               LegalPersonOwnerCode = l.LegalPerson != null ? l.LegalPerson.TaxNumber : null,
               Address = new
               {
                   l.Address.Id,
                   l.Address.RepublicId,
                   l.Address.ProvinceId,
                   l.Address.CommunityId,
                   l.Address.StreetAndNumber,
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
                       .FirstOrDefault()
               }
           })
           .FirstOrDefaultAsync(cancellationToken)
           ?? throw new NotFoundException(nameof(Land));

        var coOwnersData = await context.AssetCoOwnerships
           .AsNoTracking()
           .Where(a => a.AssetId == id && a.AssetType == AssetType.Land)
           .Include(a => a.Person)
               .ThenInclude(p => p.PersonTranslations)
           .ToListAsync(cancellationToken);

        var coOwners = coOwnersData.Select(a => new CoOwnerResponse
        {
            Id = a.PersonId,
            FullName = TranslationHelper.GetLocalizedValue(a.Person.PersonTranslations, langCode, t => t.FirstName) + " " +
                       TranslationHelper.GetLocalizedValue(a.Person.PersonTranslations, langCode, t => t.LastName),
            SocialCard = a.Person.SocialCard,
            OwnershipPercentage = a.OwnershipPercentage
        }).ToList();

        string? ownerFullName = null;
        string? ownerSocialCard = null;

        if (landData.PersonOwnerTranslations != null)
        {
            ownerFullName = TranslationHelper.GetLocalizedValue(landData.PersonOwnerTranslations, langCode, t => t.FirstName)
                             + " " +
                             TranslationHelper.GetLocalizedValue(landData.PersonOwnerTranslations, langCode, t => t.LastName);
            ownerSocialCard = landData.PersonOwnerSocialCard;
        }
        if (landData.LegalPersonOwnerName != null)
        {
            ownerFullName += landData.LegalPersonOwnerCode != null
                    ? $" ({landData.LegalPersonOwnerName} - {landData.LegalPersonOwnerCode})"
                    : $" ({landData.LegalPersonOwnerName})";
        }

        var landResponse = new LandResponse
        {
            Id = landData.Id,
            LandType = landData.LandType,
            Area = landData.Area,
            CertificateNumber = landData.CertificateNumber,
            HasCertificateFiles = landData.HasCertificateFiles,
            VerificationStatus = landData.VerificationStatus,
            Address = new AddressResponse
            {
                Id = landData.Address.Id,
                RepublicId = landData.Address.RepublicId,
                ProvinceId = landData.Address.ProvinceId,
                CommunityId = landData.Address.CommunityId,
                StreetAndNumber = landData.Address.StreetAndNumber,
                RepublicName = landData.Address.RepublicName,
                ProvinceName = landData.Address.ProvinceName,
                CommunityName = landData.Address.CommunityName
            },
            Owner = new OwnerResponse
            {
                FullName = ownerFullName!,
                SocialCard = ownerSocialCard!
            },
            CoOwners = coOwners
            // Optional: uncomment when needed
            //Files = l.LandFiles.Select(f => new FileMetadataResponse
            //{
            //    Id = f.FileMetadata.Id,
            //    Filename = f.FileMetadata.Filename,
            //    Path = f.FileMetadata.Path,
            //    FileSize = f.FileMetadata.FileSize,
            //    Extenstion = f.FileMetadata.Extenstion,
            //    CopyPath = $"{copyPath}/{f.FileMetadata.Path}"
            //}).ToList()
        };

        return landResponse;
    }
}
