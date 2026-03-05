using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Helpers.Translation;
using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.MovableProperties.Models.Queries;
using ArtsakhApp.Application.MovableProperties.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.MovableProperties;
public partial class MovablePropertyService
{
    public async Task<PaginatedList<MovablePropertyInfoResponse>> GetPaginatedAsync(
        GetPaginatedMovablePropertiesQuery query,
        CancellationToken cancellationToken)
    {
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
        var langCode = LanguageHelper.ToCode(query.Language);

        var movablePropertiesQueryable = BuildMovablePropertiesQuery(query);

        var assetType = AssetType.MovableProperty;

        var queryable = movablePropertiesQueryable
             .OrderByDescending(b => b.Created)
             .Select(b => new
             {
                 Property = b,
                 FirstCoOwnerSocialCard = context.AssetCoOwnerships
                     .Where(a => a.AssetId == b.Id && a.AssetType == assetType)
                     .OrderBy(a => a.Created)
                     .Select(a => a.Person.SocialCard)
                     .FirstOrDefault(),
                 AdditionalCoOwnerCount = Math.Max(
                     context.AssetCoOwnerships.Count(a => a.AssetId == b.Id && a.AssetType == assetType) - 1, 0)
             })
             .AsNoTracking();

        var list = await queryable.PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);

        var result = list.Items.Select(x => new MovablePropertyInfoResponse
        {
            Id = x.Property.Id,
            Code = x.Property.Code,
            Type = x.Property.Type,
            Brand = x.Property.Brand,
            BodyType = x.Property.BodyType,
            ReleaseDate = x.Property.ReleaseDate,
            VinCode = x.Property.VinCode,
            RegistrationNumber = x.Property.RegistrationNumber,
            VerificationStatus = x.Property.VerificationStatus,
            HasCertificateFiles = x.Property.HasCertificateFiles,
            HasTechnicalPassportFiles = x.Property.HasTechnicalPassportFiles,
            FirstCoOwnerSocialCard = x.FirstCoOwnerSocialCard,
            AdditionalCoOwnerCount = x.AdditionalCoOwnerCount,
            OwnerPersonId = x.Property.LegalPerson != null ? x.Property.LegalPerson.PersonId : x.Property.PersonId,
            OwnerFullName = x.Property.LegalPerson != null ? x.Property.LegalPerson.Name
                : TranslationHelper.GetFullName(x.Property.Person.PersonTranslations, langCode),
        }).ToList();

        return new PaginatedList<MovablePropertyInfoResponse>(result, list.TotalCount, query.PageNumber, query.PageSize);
    }
}
