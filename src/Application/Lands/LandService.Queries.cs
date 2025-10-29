using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Exports;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application.Lands.Models.Queries;
using ArtsakhApp.Application.Lands.Models.Responses;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;
using OfficeOpenXml;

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
            OwnerFullName = ownerFullName,
            OwnerSocialCard = ownerSocialCard,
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

    public async Task<PaginatedList<LandInfoResponse>> GetAllPaginatedAsync(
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

    public async Task<List<LandResponse>> GetUserLandsAsync(
        GetUserLandsQuery query,
        CancellationToken cancellationToken)
    {
        var language = query.Language;
        var langCode = LanguageHelper.ToCode(language);
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();

        var landsQuery = context.Lands.AsNoTracking();

        var personId = query.LegalPersonId.HasValue ? (Guid?)null : (query.PersonId ?? CurrentPersonId);

        if (query.LegalPersonId.HasValue)
        {
            landsQuery = landsQuery.Where(b => b.LegalPersonId == query.LegalPersonId.Value);
        }
        else
        {
            landsQuery = landsQuery.Where(b =>
                 b.PersonId == personId
                 || context.AssetCoOwnerships
                     .Any(a => a.AssetId == b.Id && a.PersonId == personId && a.AssetType == AssetType.Land)
             );
        }

        var lands = await landsQuery
            .OrderByDescending(l => l.Created)
            .Select(l => new
            {
                l.Id,
                l.LandType,
                l.Area,
                l.CertificateNumber,
                l.HasCertificateFiles,
                l.VerificationStatus,
                l.Code,
                Address = new
                {
                    l.Address.Id,
                    l.Address.Republic.RepublicContents,
                    l.Address.Province.ProvinceContents,
                    l.Address.Community.CommunityContents,
                    l.Address.StreetAndNumber
                },
                CoOwners = context.AssetCoOwnerships
                    .Where(a => a.AssetId == l.Id && a.AssetType == AssetType.Land)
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
                    : (l.PersonId != personId
                        && context.AssetCoOwnerships
                            .Any(a => a.AssetId == l.Id && a.PersonId == personId && a.AssetType == AssetType.Land))
            })
            .ToListAsync(cancellationToken);

        var result = lands.Select(l => new LandResponse
        {
            Id = l.Id,
            LandType = l.LandType,
            Area = l.Area,
            CertificateNumber = l.CertificateNumber,
            HasCertificateFiles = l.HasCertificateFiles,
            VerificationStatus = l.VerificationStatus,
            Code = l.Code,
            Address = new AddressResponse
            {
                Id = l.Address.Id,
                RepublicName = l.Address.RepublicContents.FirstOrDefault(r => r.Language == language)?.Name ?? "",
                ProvinceName = l.Address.ProvinceContents.FirstOrDefault(p => p.Language == language)?.Name ?? "",
                CommunityName = l.Address.CommunityContents.FirstOrDefault(c => c.Language == language)?.Name ?? "",
                StreetAndNumber = l.Address.StreetAndNumber
            },
            CoOwners = [.. l.CoOwners.Select(co => new CoOwnerResponse
           {
               Id = co.PersonId,
               FullName = TranslationHelper.GetLocalizedValue(co.PersonTranslations, langCode, t => t.FirstName) + " " +
                  TranslationHelper.GetLocalizedValue(co.PersonTranslations, langCode, t => t.LastName) + " " +
                  TranslationHelper.GetLocalizedValue(co.PersonTranslations, langCode, t => t.MiddleName),
               SocialCard = co.SocialCard,
               OwnershipPercentage = co.OwnershipPercentage,
               Birthdate = co.Birthdate
           })],
            IsAttached = l.IsAttached
        }).ToList();

        return result;
    }

    public async Task<List<CoOwnedLandResponse>> GetCoOwnedLandsAsync(
        GetCoOwnedLandsQuery query,
        CancellationToken cancellationToken)
    {
        var language = query.Language;
        var langCode = LanguageHelper.ToCode(language);
        var personId = query.PersonId;

        var coOwnedLandIds = await context.AssetCoOwnerships
            .AsNoTracking()
            .Where(a => a.PersonId == personId && a.AssetType == AssetType.Land)
            .Select(a => a.AssetId)
            .Distinct()
            .ToListAsync(cancellationToken);

        if (coOwnedLandIds.Count == 0)
            return [];

        var lands = await context.Lands
            .AsNoTracking()
            .Where(l => coOwnedLandIds.Contains(l.Id))
            .OrderByDescending(l => l.Created)
            .Select(l => new
            {
                l.Id,
                l.LandType,
                l.Area,
                l.CertificateNumber,
                l.HasCertificateFiles,
                l.VerificationStatus,
                OwnerId = l.PersonId,
                OwnerTranslations = l.Person != null ? l.Person.PersonTranslations : null,
                OwnerSocialCard = l.Person != null ? l.Person.SocialCard : null,
                LegalPersonName = l.LegalPerson != null ? l.LegalPerson.Name : null,
                LegalPersonTaxNumber = l.LegalPerson != null ? l.LegalPerson.TaxNumber : null,
                Address = new
                {
                    l.Address.Id,
                    l.Address.StreetAndNumber,
                    l.Address.Republic.RepublicContents,
                    l.Address.Province.ProvinceContents,
                    l.Address.Community.CommunityContents
                }
            })
            .ToListAsync(cancellationToken);

        var coOwnersRaw = await context.AssetCoOwnerships
            .AsNoTracking()
            .Where(a => coOwnedLandIds.Contains(a.AssetId) && a.AssetType == AssetType.Land)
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

        return [.. lands.Select(l =>
       {
           var coOwners = coOwnersGrouped.TryGetValue(l.Id, out var value)
               ? value.Where(co => co.Id != l.OwnerId).ToList()
               : [];

           return new CoOwnedLandResponse
           {
               Id = l.Id,
               LandType = l.LandType,
               Area = l.Area,
               CertificateNumber = l.CertificateNumber,
               HasCertificateFiles = l.HasCertificateFiles,
               VerificationStatus = l.VerificationStatus,
               Address = new AddressResponse
               {
                   Id = l.Address.Id,
                   StreetAndNumber = l.Address.StreetAndNumber,
                   RepublicName = l.Address.RepublicContents.FirstOrDefault(r => r.Language == language)?.Name ?? "",
                   ProvinceName = l.Address.ProvinceContents.FirstOrDefault(p => p.Language == language)?.Name ?? "",
                   CommunityName = l.Address.CommunityContents.FirstOrDefault(c => c.Language == language)?.Name ?? ""
               },
               Owner = new OwnerResponse
               {
                   Id = l.OwnerId ?? Guid.Empty,
                   FullName = l.OwnerTranslations != null
                       ? TranslationHelper.GetLocalizedValue(l.OwnerTranslations, langCode, t => t.FirstName) + " " +
                         TranslationHelper.GetLocalizedValue(l.OwnerTranslations, langCode, t => t.LastName)
                       : l.LegalPersonName ?? string.Empty,
                   SocialCard = l.OwnerSocialCard ?? l.LegalPersonTaxNumber ?? string.Empty
               },
               CoOwners = coOwners
           };
       })];
    }

    public async Task<List<LandResponse>> GetFamilyLandsAsync(GetFamilyLandsQuery query, CancellationToken cancellationToken)
    {
        var language = query.Language;
        var langCode = LanguageHelper.ToCode(language);

        var familyIds = await context.PersonRelationships
               .AsNoTracking()
               .Where(r => r.FromPersonId == query.HeadPersonId)
               .Select(r => r.ToPersonId)
               .ToListAsync(cancellationToken);

        familyIds.Add(query.HeadPersonId);

        var lands = await context.Lands
            .AsNoTracking()
            .Where(b => b.PersonId != null && familyIds.Contains((Guid)b.PersonId))
            .OrderByDescending(l => l.Created)
            .Select(l => new
            {
                l.Id,
                l.LandType,
                l.Area,
                l.CertificateNumber,
                l.HasCertificateFiles,
                l.VerificationStatus,
                l.Person.PersonTranslations,
                l.Person.SocialCard,
                l.Code,
                Address = new
                {
                    l.Address.Id,
                    l.Address.Republic.RepublicContents,
                    l.Address.Province.ProvinceContents,
                    l.Address.Community.CommunityContents,
                    l.Address.StreetAndNumber
                },
                CoOwners = context.AssetCoOwnerships
                    .Where(a => a.AssetId == l.Id && a.AssetType == AssetType.Land)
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

        var result = lands.Select(l => new LandResponse
        {
            Id = l.Id,
            LandType = l.LandType,
            Area = l.Area,
            CertificateNumber = l.CertificateNumber,
            HasCertificateFiles = l.HasCertificateFiles,
            VerificationStatus = l.VerificationStatus,
            Code = l.Code,
            Address = new AddressResponse
            {
                Id = l.Address.Id,
                RepublicName = l.Address.RepublicContents.FirstOrDefault(r => r.Language == language)?.Name ?? "",
                ProvinceName = l.Address.ProvinceContents.FirstOrDefault(p => p.Language == language)?.Name ?? "",
                CommunityName = l.Address.CommunityContents.FirstOrDefault(c => c.Language == language)?.Name ?? "",
                StreetAndNumber = l.Address.StreetAndNumber
            },
            OwnerFullName = TranslationHelper.GetLocalizedValue(l.PersonTranslations, langCode, t => t.FirstName) + " " +
                            TranslationHelper.GetLocalizedValue(l.PersonTranslations, langCode, t => t.LastName),
            OwnerSocialCard = l.SocialCard,
            CoOwners = [.. l.CoOwners.Select(co => new CoOwnerResponse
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


    public async Task<MemoryStream?> ExportLandsAsync(GetPaginatedLandsQuery query, CancellationToken cancellationToken)
    {
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
        var language = query.Language;
        var langCode = LanguageHelper.ToCode(language);

        var assetType = AssetType.Land;

        var landsQueryable = BuildLandsQuery(query);

        var landsList = await landsQueryable
            .OrderByDescending(b => b.Created)
            .Select(x => new
            {
                Land = x,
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
                CoOwners = context.AssetCoOwnerships
                    .Where(a => a.AssetId == x.Id && a.AssetType == assetType)
                    .OrderBy(a => a.Created)
                    .Select(a => a.Person.SocialCard)
                    .ToList(),
            })
            .AsNoTracking().ToListAsync(cancellationToken);

        if (landsList == null || landsList.Count == 0)
        {
            return null;
        }

        ExcelPackage excelPackage = new ExcelPackage();

        var worksheet = excelPackage.Workbook.Worksheets.Add("sheet");
        var headers = ExportHeadersProvider.GetHeaders(ExportType.Lands, query.Language);
        for (int i = 0; i < headers.Count; i++)
        {
            worksheet.Cells[1, i + 1].Value = headers[i];
        }

        int Y = 2;
        int x = 1;

        foreach (var item in landsList)
        {
            var ownerFullName = item.Land.LegalPerson != null ? item.Land.LegalPerson.Name
                            : TranslationHelper.GetLocalizedValue(item.Land.Person.PersonTranslations, langCode, t => t.FirstName)
                            + " " +
                            TranslationHelper.GetLocalizedValue(item.Land.Person.PersonTranslations, langCode, t => t.LastName);

            worksheet.Cells[Y, 1].Value = x;
            worksheet.Cells[Y, 2].Value = item.Land.Code;
            worksheet.Cells[Y, 3].Value = item.Land.LandType;
            worksheet.Cells[Y, 4].Value = item.Land.CertificateNumber;
            worksheet.Cells[Y, 5].Value = item.Land.Area;

            worksheet.Cells[Y, 6].Value = AddressHelper.FormatFullAddress(item.Address);

            worksheet.Cells[Y, 7].Value = ownerFullName;
            worksheet.Cells[Y, 8].Value = string.Join(", ", item.CoOwners);
            worksheet.Cells[Y, 9].Value = item.Land.VerificationStatus.ToLocalizedString(query.Language);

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

    private IQueryable<Land> BuildLandsQuery(GetPaginatedLandsQuery query)
    {
        var landsQueryable = context.Lands
         .AsNoTracking()
         .Include(l => l.Person)
              .ThenInclude(p => p.PersonTranslations)
         .Include(b => b.LegalPerson)
         .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Code))
            landsQueryable = landsQueryable.Where(u => u.Code!.Contains(query.Code));

        if (!string.IsNullOrWhiteSpace(query.CertificateNumber))
            landsQueryable = landsQueryable.Where(u => u.CertificateNumber!.Contains(query.CertificateNumber));

        if (query.MinArea.HasValue)
            landsQueryable = landsQueryable.Where(x => x.Area >= query.MinArea.Value);

        if (query.MaxArea.HasValue)
            landsQueryable = landsQueryable.Where(x => x.Area <= query.MaxArea.Value);

        if (query.LandType.HasValue)
            landsQueryable = landsQueryable.Where(u => u.LandType == query.LandType.Value);

        if (query.RepublicId.HasValue)
            landsQueryable = landsQueryable.Where(u => u.Address.RepublicId == query.RepublicId);

        if (query.ProvinceId.HasValue)
            landsQueryable = landsQueryable.Where(u => u.Address.ProvinceId == query.ProvinceId);

        if (query.CommunityId.HasValue)
            landsQueryable = landsQueryable.Where(u => u.Address.CommunityId == query.CommunityId);

        if (!string.IsNullOrWhiteSpace(query.StreetAndNumber))
            landsQueryable = landsQueryable.Where(u => u.Address.StreetAndNumber.Contains(query.StreetAndNumber));

        if (query.VerificationStatus != VerificationStatus.None)
            landsQueryable = landsQueryable.Where(u => u.VerificationStatus == query.VerificationStatus);

        return landsQueryable;
    }
}
