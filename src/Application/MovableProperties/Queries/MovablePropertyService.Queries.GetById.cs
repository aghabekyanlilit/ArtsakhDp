using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application.MovableProperties.Models.Responses;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.MovableProperties;
public partial class MovablePropertyService
{
    public async Task<MovablePropertyResponse> GetByIdAsync(Guid id, Language language, CancellationToken cancellationToken)
    {
        await permissionCheckerService.EnsureCanViewAssetAsync(id, AssetType.MovableProperty, cancellationToken);

        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
        var langCode = LanguageHelper.ToCode(language);

        var movableProperty = await context.MovableProperties
            .AsNoTracking()
            .Where(mp => mp.Id == id)
            .Select(mp => new
            {
                mp.Id,
                mp.Type,
                mp.Brand,
                mp.BodyType,
                mp.ReleaseDate,
                mp.VinCode,
                mp.RegistrationNumber,
                mp.HasCertificateFiles,
                mp.HasTechnicalPassportFiles,
                mp.VerificationStatus,
                PersonOwnerTranslations = mp.Person != null ? mp.Person.PersonTranslations : mp.LegalPerson.Person.PersonTranslations,
                PersonOwnerSocialCard = mp.Person != null ? mp.Person.SocialCard : mp.LegalPerson.Person.SocialCard,

                LegalPersonOwnerName = mp.LegalPerson != null ? mp.LegalPerson.Name : null,
                LegalPersonOwnerCode = mp.LegalPerson != null ? mp.LegalPerson.TaxNumber : null
            })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException(nameof(MovableProperty));

        var coOwnersData = await context.AssetCoOwnerships
             .AsNoTracking()
             .Where(a => a.AssetId == id && a.AssetType == AssetType.MovableProperty)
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

        string? ownerFullName = null;
        string? ownerSocialCard = null;

        if (movableProperty.PersonOwnerTranslations != null)
        {
            ownerFullName = TranslationHelper.GetLocalizedValue(movableProperty.PersonOwnerTranslations, langCode, t => t.FirstName)
                             + " " +
                             TranslationHelper.GetLocalizedValue(movableProperty.PersonOwnerTranslations, langCode, t => t.LastName);
            ownerSocialCard = movableProperty.PersonOwnerSocialCard;
        }

        if (movableProperty.LegalPersonOwnerName != null)
        {
            ownerFullName += movableProperty.LegalPersonOwnerCode != null
                    ? $" ({movableProperty.LegalPersonOwnerName} - {movableProperty.LegalPersonOwnerCode})"
                    : $" ({movableProperty.LegalPersonOwnerName})";
        }

        return new MovablePropertyResponse
        {
            Id = movableProperty.Id,
            Type = movableProperty.Type,
            Brand = movableProperty.Brand,
            BodyType = movableProperty.BodyType,
            ReleaseDate = movableProperty.ReleaseDate,
            VinCode = movableProperty.VinCode,
            RegistrationNumber = movableProperty.RegistrationNumber,
            HasCertificateFiles = movableProperty.HasCertificateFiles,
            HasTechnicalPassportFiles = movableProperty.HasTechnicalPassportFiles,
            VerificationStatus = movableProperty.VerificationStatus,
            Owner = new OwnerResponse
            {
                FullName = ownerFullName!,
                SocialCard = ownerSocialCard!
            },
            CoOwners = coOwners
        };
    }
}
