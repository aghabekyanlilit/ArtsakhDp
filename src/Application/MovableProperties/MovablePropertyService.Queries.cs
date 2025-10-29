using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Exports;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application.Lands.Models.Queries;
using ArtsakhApp.Application.MovableProperties.Models.Queries;
using ArtsakhApp.Application.MovableProperties.Models.Responses;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;
using OfficeOpenXml;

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
            OwnerFullName = ownerFullName,
            OwnerSocialCard = ownerSocialCard,
            CoOwners = coOwners
        };
    }

    public async Task<PaginatedList<MovablePropertyInfoResponse>> GetAllPaginatedAsync(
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
            OwnerFullName = x.Property.LegalPerson != null ? x.Property.LegalPerson.Name
                : TranslationHelper.GetLocalizedValue(x.Property.Person.PersonTranslations, langCode, t => t.FirstName)
                + " " +
                TranslationHelper.GetLocalizedValue(x.Property.Person.PersonTranslations, langCode, t => t.LastName),
        }).ToList();

        return new PaginatedList<MovablePropertyInfoResponse>(result, list.TotalCount, query.PageNumber, query.PageSize);
    }

    public async Task<List<MovablePropertyResponse>> GetUserMovablePropertiesAsync(
        GetUserMovablePropertiesQuery query,
        CancellationToken cancellationToken)
    {
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
        var language = query.Language;
        var langCode = LanguageHelper.ToCode(language);

        var movablePropertiesQuery = context.MovableProperties.AsNoTracking();

        var personId = query.LegalPersonId.HasValue ? (Guid?)null : (query.PersonId ?? CurrentPersonId);

        if (query.LegalPersonId.HasValue)
        {
            movablePropertiesQuery = movablePropertiesQuery.Where(b => b.LegalPersonId == query.LegalPersonId.Value);
        }
        else
        {
            movablePropertiesQuery = movablePropertiesQuery.Where(b =>
                 b.PersonId == personId
                 || context.AssetCoOwnerships
                     .Any(a => a.AssetId == b.Id && a.PersonId == personId && a.AssetType == AssetType.MovableProperty)
             );
        }

        var movables = await movablePropertiesQuery
            .OrderByDescending(b => b.Created)
            .Select(b => new
            {
                b.Id,
                b.Type,
                b.Brand,
                b.BodyType,
                b.ReleaseDate,
                b.VinCode,
                b.RegistrationNumber,
                b.HasCertificateFiles,
                b.HasTechnicalPassportFiles,
                b.VerificationStatus,
                b.Code,
                CoOwners = context.AssetCoOwnerships
                    .Where(a => a.AssetId == b.Id && a.AssetType == AssetType.MovableProperty)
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
                    : (b.PersonId != personId
                        && context.AssetCoOwnerships
                            .Any(a => a.AssetId == b.Id && a.PersonId == personId && a.AssetType == AssetType.MovableProperty))
            })
            .ToListAsync(cancellationToken);

        var result = movables.Select(b => new MovablePropertyResponse
        {
            Id = b.Id,
            Type = b.Type,
            Brand = b.Brand,
            BodyType = b.BodyType,
            ReleaseDate = b.ReleaseDate,
            VinCode = b.VinCode,
            RegistrationNumber = b.RegistrationNumber,
            HasCertificateFiles = b.HasCertificateFiles,
            HasTechnicalPassportFiles = b.HasTechnicalPassportFiles,
            VerificationStatus = b.VerificationStatus,
            Code = b.Code,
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

    public async Task<List<CoOwnedMovablePropertyResponse>> GetCoOwnedMovablePropertiesAsync(
        GetCoOwnedMovablePropertiesQuery query,
        CancellationToken cancellationToken)
    {
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
        var language = query.Language;
        var langCode = LanguageHelper.ToCode(language);
        var personId = query.PersonId;

        var coOwnedMovableIds = await context.AssetCoOwnerships
            .AsNoTracking()
            .Where(a => a.PersonId == personId && a.AssetType == AssetType.MovableProperty)
            .Select(a => a.AssetId)
            .Distinct()
            .ToListAsync(cancellationToken);

        if (coOwnedMovableIds.Count == 0)
            return [];

        var movables = await context.MovableProperties
            .AsNoTracking()
            .Where(b => coOwnedMovableIds.Contains(b.Id))
            .OrderByDescending(b => b.Created)
            .Select(b => new
            {
                b.Id,
                b.Type,
                b.Brand,
                b.BodyType,
                b.ReleaseDate,
                b.VinCode,
                b.RegistrationNumber,
                b.HasCertificateFiles,
                b.HasTechnicalPassportFiles,
                b.VerificationStatus,
                OwnerId = b.LegalPersonId ?? b.PersonId,
                OwnerTranslations = b.Person != null ? b.Person.PersonTranslations : null,
                OwnerSocialCard = b.Person != null ? b.Person.SocialCard : null,
                LegalPersonName = b.LegalPerson != null ? b.LegalPerson.Name : null,
                LegalPersonTaxNumber = b.LegalPerson != null ? b.LegalPerson.TaxNumber : null,
                MovablePropertyFiles = b.MovablePropertyFiles.Select(f => new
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
                }).ToList()
            })
            .ToListAsync(cancellationToken);

        var coOwnersRaw = await context.AssetCoOwnerships
            .AsNoTracking()
            .Where(a => coOwnedMovableIds.Contains(a.AssetId) && a.AssetType == AssetType.MovableProperty)
            .Select(a => new
            {
                a.PersonId,
                a.AssetId,
                a.OwnershipPercentage,
                a.Person.SocialCard,
                a.Person.PersonTranslations
            })
            .ToListAsync(cancellationToken);

        var coOwnersGrouped = coOwnersRaw
            .GroupBy(c => c.AssetId)
            .ToDictionary(
                g => g.Key,
                g => g.Select(a => new CoOwnerResponse
                {
                    Id = a.PersonId,
                    FullName = TranslationHelper.GetLocalizedValue(a.PersonTranslations, langCode, t => t.FirstName) + " " +
                               TranslationHelper.GetLocalizedValue(a.PersonTranslations, langCode, t => t.LastName),
                    SocialCard = a.SocialCard,
                    OwnershipPercentage = a.OwnershipPercentage
                }).ToList()
            );

        return [.. movables.Select(b =>
        {
            var coOwners = coOwnersGrouped.TryGetValue(b.Id, out var value)
                ? [.. value]
                : new List<CoOwnerResponse>();

            return new CoOwnedMovablePropertyResponse
            {
                Id = b.Id,
                Type = b.Type,
                Brand = b.Brand,
                BodyType = b.BodyType,
                ReleaseDate = b.ReleaseDate,
                VinCode = b.VinCode,
                RegistrationNumber = b.RegistrationNumber,
                HasCertificateFiles = b.HasCertificateFiles,
                HasTechnicalPassportFiles = b.HasTechnicalPassportFiles,
                VerificationStatus = b.VerificationStatus,
                Owner = new OwnerResponse
                {
                    Id = b.OwnerId ?? Guid.Empty,
                    FullName = b.OwnerTranslations != null
                         ? TranslationHelper.GetLocalizedValue(b.OwnerTranslations, langCode, t => t.FirstName) + " " +
                           TranslationHelper.GetLocalizedValue(b.OwnerTranslations, langCode, t => t.LastName)
                         : b.LegalPersonName ?? string.Empty,
                    SocialCard = b.OwnerSocialCard ?? b.LegalPersonTaxNumber ?? string.Empty
                },
                CoOwners = coOwners
            };
        })];
    }

    public async Task<List<MovablePropertyResponse>> GetFamilyMovablePropertiesAsync(
        GetFamilyMovablePropertiesQuery query,
        CancellationToken cancellationToken)
    {
        var langCode = LanguageHelper.ToCode(query.Language);

        var familyIds = await context.PersonRelationships
          .AsNoTracking()
          .Where(r => r.FromPersonId == query.HeadPersonId)
          .Select(r => r.ToPersonId)
          .ToListAsync(cancellationToken);

        familyIds.Add(query.HeadPersonId);

        var movables = await context.MovableProperties
            .AsNoTracking()
            .Where(b => b.PersonId != null && familyIds.Contains((Guid)b.PersonId))
            .OrderByDescending(b => b.Created)
            .Select(b => new
            {
                b.Id,
                b.Type,
                b.Brand,
                b.BodyType,
                b.ReleaseDate,
                b.VinCode,
                b.RegistrationNumber,
                b.HasCertificateFiles,
                b.HasTechnicalPassportFiles,
                b.VerificationStatus,
                b.Person.PersonTranslations,
                b.Person.SocialCard,
                b.Code,
                CoOwners = context.AssetCoOwnerships
                    .Where(a => a.AssetId == b.Id && a.AssetType == AssetType.MovableProperty)
                    .Select(a => new
                    {
                        a.Id,
                        a.PersonId,
                        a.OwnershipPercentage,
                        a.Person.SocialCard,
                        a.Person.PersonTranslations
                    }).ToList()
            })
            .ToListAsync(cancellationToken);

        var result = movables.Select(b => new MovablePropertyResponse
        {
            Id = b.Id,
            Type = b.Type,
            Brand = b.Brand,
            BodyType = b.BodyType,
            ReleaseDate = b.ReleaseDate,
            VinCode = b.VinCode,
            RegistrationNumber = b.RegistrationNumber,
            HasCertificateFiles = b.HasCertificateFiles,
            HasTechnicalPassportFiles = b.HasTechnicalPassportFiles,
            VerificationStatus = b.VerificationStatus,
            Code = b.Code,
            OwnerFullName = TranslationHelper.GetLocalizedValue(b.PersonTranslations, langCode, t => t.FirstName) + " " +
                            TranslationHelper.GetLocalizedValue(b.PersonTranslations, langCode, t => t.LastName),
            OwnerSocialCard = b.SocialCard,
            CoOwners = [.. b.CoOwners.Select(co => new CoOwnerResponse
            {
                Id = co.PersonId,
                FullName = TranslationHelper.GetLocalizedValue(co.PersonTranslations, langCode, t => t.FirstName) + " " +
                           TranslationHelper.GetLocalizedValue(co.PersonTranslations, langCode, t => t.LastName),
                SocialCard = co.SocialCard,
                OwnershipPercentage = co.OwnershipPercentage
            })]
        }).ToList();

        return result;
    }

    public async Task<MemoryStream?> ExportMovablePropertiesAsync(GetPaginatedMovablePropertiesQuery query, CancellationToken cancellationToken)
    {
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
        var language = query.Language;
        var langCode = LanguageHelper.ToCode(language);

        var assetType = AssetType.MovableProperty;

        var movablePropertiesQueryable = BuildMovablePropertiesQuery(query);

        var movablePropertiesList = await movablePropertiesQueryable
            .OrderByDescending(b => b.Created)
            .Select(x => new
            {
                MovableProperty = x,
                CoOwners = context.AssetCoOwnerships
                    .Where(a => a.AssetId == x.Id && a.AssetType == assetType)
                    .OrderBy(a => a.Created)
                    .Select(a => a.Person.SocialCard)
                    .ToList(),
            })
            .AsNoTracking().ToListAsync(cancellationToken);

        if (movablePropertiesList == null || movablePropertiesList.Count == 0)
        {
            return null;
        }

        ExcelPackage excelPackage = new ExcelPackage();

        var worksheet = excelPackage.Workbook.Worksheets.Add("sheet");
        var headers = ExportHeadersProvider.GetHeaders(ExportType.MovableProperties, query.Language);
        for (int i = 0; i < headers.Count; i++)
        {
            worksheet.Cells[1, i + 1].Value = headers[i];
        }

        int Y = 2;
        int x = 1;

        foreach (var item in movablePropertiesList)
        {
            var ownerFullName = item.MovableProperty.LegalPerson != null ? item.MovableProperty.LegalPerson.Name
                            : TranslationHelper.GetLocalizedValue(item.MovableProperty.Person.PersonTranslations, langCode, t => t.FirstName)
                            + " " +
                            TranslationHelper.GetLocalizedValue(item.MovableProperty.Person.PersonTranslations, langCode, t => t.LastName);

            worksheet.Cells[Y, 1].Value = x;
            worksheet.Cells[Y, 2].Value = item.MovableProperty.Code;
            worksheet.Cells[Y, 3].Value = item.MovableProperty.Type;
            worksheet.Cells[Y, 4].Value = item.MovableProperty.RegistrationNumber;
            worksheet.Cells[Y, 5].Value = item.MovableProperty.Brand;

            worksheet.Cells[Y, 6].Value = item.MovableProperty.BodyType;

            worksheet.Cells[Y, 7].Value = item.MovableProperty.ReleaseDate;
            worksheet.Cells[Y, 8].Value = item.MovableProperty.VinCode;
            worksheet.Cells[Y, 9].Value = ownerFullName;
            worksheet.Cells[Y, 10].Value = string.Join(", ", item.CoOwners);
            worksheet.Cells[Y, 11].Value = item.MovableProperty.VerificationStatus.ToLocalizedString(query.Language);

            Y++;
            x++;
        }

        worksheet.Row(1).Style.Font.Bold = true;
        worksheet.Cells.Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
        worksheet.Cells.Style.VerticalAlignment = OfficeOpenXml.Style.ExcelVerticalAlignment.Center;
        worksheet.Cells[worksheet.Dimension.Address].AutoFitColumns();
        worksheet.Cells["E1"].AutoFitColumns(10, 100);
        worksheet.Cells["F1"].AutoFitColumns(10, 100);

        MemoryStream stream = new MemoryStream();
        excelPackage.SaveAs(stream);
        stream.Position = 0;
        return stream;
    }

    private IQueryable<MovableProperty> BuildMovablePropertiesQuery(GetPaginatedMovablePropertiesQuery query)
    {
        var movablePropertiesQueryable = context.MovableProperties
            .AsNoTracking()
            .Include(mp => mp.Person)
                .ThenInclude(p => p.PersonTranslations)
            .Include(b => b.LegalPerson)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Code))
            movablePropertiesQueryable = movablePropertiesQueryable.Where(u => u.Code!.Contains(query.Code));

        if (!string.IsNullOrWhiteSpace(query.Brand))
            movablePropertiesQueryable = movablePropertiesQueryable.Where(u => u.Brand!.Contains(query.Brand));

        if (!string.IsNullOrWhiteSpace(query.BodyType))
            movablePropertiesQueryable = movablePropertiesQueryable.Where(u => u.BodyType!.Contains(query.BodyType));

        if (DateTime.TryParse(query.ReleaseDateStart, out var startDate))
            movablePropertiesQueryable = movablePropertiesQueryable.Where(u => u.ReleaseDate >= startDate.Date);

        if (DateTime.TryParse(query.ReleaseDateEnd, out var endDate))
            movablePropertiesQueryable = movablePropertiesQueryable.Where(u => u.ReleaseDate <= endDate.Date);

        if (!string.IsNullOrWhiteSpace(query.VinCode))
            movablePropertiesQueryable = movablePropertiesQueryable.Where(u => u.VinCode!.Contains(query.VinCode));

        if (!string.IsNullOrWhiteSpace(query.RegistrationNumber))
            movablePropertiesQueryable = movablePropertiesQueryable.Where(u => u.RegistrationNumber!.Contains(query.RegistrationNumber));

        if (query.Type.HasValue)
            movablePropertiesQueryable = movablePropertiesQueryable.Where(u => u.Type == query.Type);

        if (query.VerificationStatus != VerificationStatus.None)
            movablePropertiesQueryable = movablePropertiesQueryable.Where(u => u.VerificationStatus == query.VerificationStatus);

        return movablePropertiesQueryable;
    }
}
