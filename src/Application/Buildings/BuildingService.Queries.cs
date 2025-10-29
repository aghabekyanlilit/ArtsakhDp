using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Exports;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application.Buildings.Models.Queries;
using ArtsakhApp.Application.Buildings.Models.Responses;
using ArtsakhApp.Application.People.Models.Queries;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;
using OfficeOpenXml;

namespace ArtsakhApp.Application.Buildings;
public partial class BuildingService
{
    public async Task<BuildingResponse> GetByIdAsync(Guid id, Language language, CancellationToken cancellationToken)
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

        if (buildingData.PersonOwnerTranslations != null)
        {
            ownerFullName = TranslationHelper.GetLocalizedValue(buildingData.PersonOwnerTranslations, langCode, t => t.FirstName)
                             + " " +
                             TranslationHelper.GetLocalizedValue(buildingData.PersonOwnerTranslations, langCode, t => t.LastName);
            ownerSocialCard = buildingData.PersonOwnerSocialCard;
        }

        if (buildingData.LegalPersonOwnerName != null)
        {
            ownerFullName += buildingData.LegalPersonOwnerCode != null
                    ? $" ({buildingData.LegalPersonOwnerName} - {buildingData.LegalPersonOwnerCode})"
                    : $" ({buildingData.LegalPersonOwnerName})";
        }

        var buildingResponse = new BuildingResponse
        {
            Id = buildingData.Id,
            BuildingType = buildingData.BuildingType,
            Area = buildingData.Area,
            CertificateNumber = buildingData.CertificateNumber,
            HasCertificateFiles = buildingData.HasCertificateFiles,
            VerificationStatus = buildingData.VerificationStatus,
            OwnerFullName = ownerFullName,
            OwnerSocialCard = ownerSocialCard,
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

    public async Task<PaginatedList<BuildingInfoResponse>> GetAllPaginatedAsync(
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

    public async Task<List<BuildingResponse>> GetUserBuildingsAsync(
        GetUserBuildingsQuery query,
        CancellationToken cancellationToken)
    {
        var language = query.Language;
        var langCode = LanguageHelper.ToCode(language);

        var buildingsQuery = context.Buildings.AsNoTracking();

        var personId = query.LegalPersonId.HasValue ? (Guid?)null : (query.PersonId ?? CurrentPersonId);

        if (query.LegalPersonId.HasValue)
        {
            buildingsQuery = buildingsQuery.Where(b => b.LegalPersonId == query.LegalPersonId.Value);
        }
        else
        {
            buildingsQuery = buildingsQuery.Where(b =>
                 b.PersonId == personId
                 || context.AssetCoOwnerships
                     .Any(a => a.AssetId == b.Id && a.PersonId == personId && a.AssetType == AssetType.Building)
             );
        }

        var buildings = await buildingsQuery
            .OrderByDescending(b => b.Created)
            .Select(b => new
            {
                b.Id,
                b.BuildingType,
                b.Area,
                b.CertificateNumber,
                b.HasCertificateFiles,
                b.RegistrationAddressId,
                b.VerificationStatus,
                b.Code,
                IsAttached = query.LegalPersonId.HasValue
                    ? false
                    : (b.PersonId != personId
                        && context.AssetCoOwnerships
                            .Any(a => a.AssetId == b.Id && a.PersonId == personId && a.AssetType == AssetType.Building))
            })
            .ToListAsync(cancellationToken);

        var addressIds = buildings.Select(b => b.RegistrationAddressId).Distinct().ToList();
        var buildingIds = buildings.Select(b => b.Id).ToList();

        var addresses = await context.Addresses
            .AsNoTracking()
            .Where(a => addressIds.Contains(a.Id))
            .Select(a => new
            {
                a.Id,
                a.StreetAndNumber,
                RepublicName = a.Republic.RepublicContents
                    .Where(rc => rc.Language == language)
                    .Select(rc => rc.Name)
                    .FirstOrDefault(),
                ProvinceName = a.Province.ProvinceContents
                    .Where(pc => pc.Language == language)
                    .Select(pc => pc.Name)
                    .FirstOrDefault(),
                CommunityName = a.Community.CommunityContents
                    .Where(cc => cc.Language == language)
                    .Select(cc => cc.Name)
                    .FirstOrDefault()
            })
            .ToListAsync(cancellationToken);

        var coOwnersRaw = await context.AssetCoOwnerships
            .AsNoTracking()
            .Where(a => buildingIds.Contains(a.AssetId) && a.AssetType == AssetType.Building)
            .Select(a => new
            {
                a.Id,
                a.PersonId,
                a.AssetId,
                a.OwnershipPercentage,
                a.Person.SocialCard,
                a.Person.PersonTranslations,
                a.Person.Birthdate
            })
            .ToListAsync(cancellationToken);

        var coOwnersGrouped = coOwnersRaw
            .GroupBy(c => c.AssetId)
            .ToDictionary(g => g.Key, g => g.Select(a => new CoOwnerResponse
            {
                Id = a.PersonId,
                FullName = TranslationHelper.GetLocalizedValue(a.PersonTranslations, langCode, t => t.FirstName) + " " +
                       TranslationHelper.GetLocalizedValue(a.PersonTranslations, langCode, t => t.LastName) + " " +
                       TranslationHelper.GetLocalizedValue(a.PersonTranslations, langCode, t => t.MiddleName),
                SocialCard = a.SocialCard,
                OwnershipPercentage = a.OwnershipPercentage,
                Birthdate = a.Birthdate
            }).ToList());

        var result = buildings.Select(b =>
        {
            var address = addresses.FirstOrDefault(a => a.Id == b.RegistrationAddressId);

            return new BuildingResponse
            {
                Id = b.Id,
                BuildingType = b.BuildingType,
                Area = b.Area,
                CertificateNumber = b.CertificateNumber,
                HasCertificateFiles = b.HasCertificateFiles,
                VerificationStatus = b.VerificationStatus,
                Code = b.Code,
                Address = address == null ? null : new AddressResponse
                {
                    Id = address.Id,
                    StreetAndNumber = address.StreetAndNumber,
                    RepublicName = address.RepublicName,
                    ProvinceName = address.ProvinceName,
                    CommunityName = address.CommunityName
                },
                CoOwners = coOwnersGrouped.TryGetValue(b.Id, out List<CoOwnerResponse>? value) ? value : [],
                IsAttached = b.IsAttached
            };
        }).ToList();

        return result;
    }


    public async Task<List<CoOwnedBuildingResponse>> GetCoOwnedBuildingsAsync(
        GetCoOwnedBuildingsQuery query, CancellationToken cancellationToken)
    {
        var language = query.Language;
        var langCode = LanguageHelper.ToCode(language);

        var personId = query.PersonId;

        var coOwnedBuildingIds = await context.AssetCoOwnerships
            .AsNoTracking()
            .Where(a => a.PersonId == personId && a.AssetType == AssetType.Building)
            .Select(a => a.AssetId)
            .Distinct()
            .ToListAsync(cancellationToken);

        if (coOwnedBuildingIds.Count == 0)
            return [];

        var buildings = await context.Buildings
            .AsNoTracking()
            .Where(b => coOwnedBuildingIds.Contains(b.Id))
            .OrderByDescending(b => b.Created)
            .Select(b => new
            {
                b.Id,
                b.BuildingType,
                b.Area,
                b.CertificateNumber,
                b.HasCertificateFiles,
                b.RegistrationAddressId,
                OwnerId = b.PersonId ?? b.LegalPersonId,
                OwnerTranslations = b.Person != null ? b.Person.PersonTranslations : null,
                OwnerSocialCard = b.Person != null ? b.Person.SocialCard : null,
                LegalPersonName = b.LegalPerson != null ? b.LegalPerson.Name : null,
                LegalPersonTaxNumber = b.LegalPerson != null ? b.LegalPerson.TaxNumber : null,
            })
            .ToListAsync(cancellationToken);

        var addressIds = buildings.Select(b => b.RegistrationAddressId).Distinct().ToList();

        var addresses = await context.Addresses
            .AsNoTracking()
            .Where(a => addressIds.Contains(a.Id))
            .Select(a => new
            {
                a.Id,
                a.StreetAndNumber,
                RepublicName = a.Republic.RepublicContents
                    .Where(rc => rc.Language == language)
                    .Select(rc => rc.Name)
                    .FirstOrDefault(),
                ProvinceName = a.Province.ProvinceContents
                    .Where(pc => pc.Language == language)
                    .Select(pc => pc.Name)
                    .FirstOrDefault(),
                CommunityName = a.Community.CommunityContents
                    .Where(cc => cc.Language == language)
                    .Select(cc => cc.Name)
                    .FirstOrDefault()
            })
            .ToListAsync(cancellationToken);

        var coOwnersRaw = await context.AssetCoOwnerships
            .AsNoTracking()
            .Where(a => coOwnedBuildingIds.Contains(a.AssetId) && a.AssetType == AssetType.Building)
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

        return [.. buildings.Select(b =>
        {
            var address = addresses.FirstOrDefault(a => a.Id == b.RegistrationAddressId);

            return new CoOwnedBuildingResponse
            {
                Id = b.Id,
                BuildingType = b.BuildingType,
                Area = b.Area,
                CertificateNumber = b.CertificateNumber,
                HasCertificateFiles = b.HasCertificateFiles,
                Address = address == null ? null : new AddressResponse
                {
                    Id = address.Id,
                    StreetAndNumber = address.StreetAndNumber,
                    RepublicName = address.RepublicName,
                    ProvinceName = address.ProvinceName,
                    CommunityName = address.CommunityName
                },
                Owner = new OwnerResponse
                {
                    Id = b.OwnerId ?? Guid.Empty,
                    FullName = b.OwnerTranslations != null
                        ? TranslationHelper.GetLocalizedValue(b.OwnerTranslations, langCode, t => t.FirstName) + " " +
                          TranslationHelper.GetLocalizedValue(b.OwnerTranslations, langCode, t => t.LastName)
                        : b.LegalPersonName ?? string.Empty,
                    SocialCard = b.OwnerSocialCard ?? b.LegalPersonTaxNumber ?? string.Empty
                },
                CoOwners = coOwnersGrouped.TryGetValue(b.Id, out var value) ? value : []
            };
        })];
    }

    public async Task<List<BuildingResponse>> GetFamilyBuildingsAsync(
        GetFamilyBuildingsQuery query,
        CancellationToken cancellationToken)
    {
        var language = query.Language;
        var langCode = LanguageHelper.ToCode(language);

        var familyIds = await context.PersonRelationships
            .AsNoTracking()
            .Where(r => r.FromPersonId == query.HeadPersonId)
            .Select(r => r.ToPersonId)
            .ToListAsync(cancellationToken);

        familyIds.Add(query.HeadPersonId);

        var buildings = await context.Buildings
            .AsNoTracking()
            .Where(b => b.PersonId != null && familyIds.Contains((Guid)b.PersonId))
            .OrderByDescending(b => b.Created)
            .Select(b => new
            {
                b.Id,
                b.BuildingType,
                b.Area,
                b.CertificateNumber,
                b.HasCertificateFiles,
                b.VerificationStatus,
                b.Person.PersonTranslations,
                b.Person.SocialCard,
                b.Code,
                RegistrationAddress = new
                {
                    b.RegistrationAddress.Id,
                    b.RegistrationAddress.Republic.RepublicContents,
                    b.RegistrationAddress.Province.ProvinceContents,
                    b.RegistrationAddress.Community.CommunityContents,
                    b.RegistrationAddress.StreetAndNumber
                },
                CoOwners = context.AssetCoOwnerships
                    .Where(a => a.AssetId == b.Id && a.AssetType == AssetType.Building)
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

        var result = buildings.Select(b => new BuildingResponse
        {
            Id = b.Id,
            BuildingType = b.BuildingType,
            Area = b.Area,
            CertificateNumber = b.CertificateNumber,
            HasCertificateFiles = b.HasCertificateFiles,
            VerificationStatus = b.VerificationStatus,
            Code = b.Code,
            Address = new AddressResponse
            {
                Id = b.RegistrationAddress.Id,
                RepublicName = b.RegistrationAddress.RepublicContents.FirstOrDefault(r => r.Language == language)?.Name ?? "",
                ProvinceName = b.RegistrationAddress.ProvinceContents.FirstOrDefault(p => p.Language == language)?.Name ?? "",
                CommunityName = b.RegistrationAddress.CommunityContents.FirstOrDefault(c => c.Language == language)?.Name ?? "",
                StreetAndNumber = b.RegistrationAddress.StreetAndNumber
            },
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

    public async Task<MemoryStream?> ExportBuildingsAsync(GetPaginatedBuildingsQuery query, CancellationToken cancellationToken)
    {
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
        var language = query.Language;
        var langCode = LanguageHelper.ToCode(language);

        var assetType = AssetType.Building;

        var buildingsQueryable = BuildBuildingsQuery(query);

        var buildingsList = await buildingsQueryable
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
                CoOwners = context.AssetCoOwnerships
                    .Where(a => a.AssetId == x.Id && a.AssetType == assetType)
                    .OrderBy(a => a.Created)
                    .Select(a => a.Person.SocialCard)
                    .ToList(),
            })
            .AsNoTracking().OrderByDescending(p => p.Building.Created).ToListAsync(cancellationToken);

        if (buildingsList == null || buildingsList.Count == 0)
        {
            return null;
        }

        ExcelPackage excelPackage = new ExcelPackage();

        var worksheet = excelPackage.Workbook.Worksheets.Add("sheet");
        var headers = ExportHeadersProvider.GetHeaders(ExportType.Buildings, query.Language);
        for (int i = 0; i < headers.Count; i++)
        {
            worksheet.Cells[1, i + 1].Value = headers[i];
        }

        int Y = 2;
        int x = 1;

        foreach (var item in buildingsList)
        {
            var ownerFullName = item.Building.LegalPerson != null ? item.Building.LegalPerson.Name
                            : TranslationHelper.GetLocalizedValue(item.Building.Person.PersonTranslations, langCode, t => t.FirstName)
                            + " " +
                            TranslationHelper.GetLocalizedValue(item.Building.Person.PersonTranslations, langCode, t => t.LastName);

            worksheet.Cells[Y, 1].Value = x;
            worksheet.Cells[Y, 2].Value = item.Building.Code;
            worksheet.Cells[Y, 3].Value = item.Building.BuildingType;
            worksheet.Cells[Y, 4].Value = item.Building.CertificateNumber;
            worksheet.Cells[Y, 5].Value = item.Building.Area;

            worksheet.Cells[Y, 6].Value = AddressHelper.FormatFullAddress(item.Address);

            worksheet.Cells[Y, 7].Value = ownerFullName;
            worksheet.Cells[Y, 8].Value = string.Join(", ", item.CoOwners);
            worksheet.Cells[Y, 9].Value = item.Building.VerificationStatus.ToLocalizedString(query.Language);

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

    private IQueryable<Building> BuildBuildingsQuery(GetPaginatedBuildingsQuery query)
    {
        var buildingsQueryable = context.Buildings
            .AsNoTracking()
            .Include(b => b.Person)
                .ThenInclude(p => p.PersonTranslations)
            .Include(b => b.LegalPerson)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Code))
            buildingsQueryable = buildingsQueryable.Where(u => u.Code!.Contains(query.Code));

        if (!string.IsNullOrWhiteSpace(query.CertificateNumber))
            buildingsQueryable = buildingsQueryable.Where(u => u.CertificateNumber!.Contains(query.CertificateNumber));

        if (query.MinArea.HasValue)
            buildingsQueryable = buildingsQueryable.Where(x => x.Area >= query.MinArea.Value);

        if (query.MaxArea.HasValue)
            buildingsQueryable = buildingsQueryable.Where(x => x.Area <= query.MaxArea.Value);

        if (query.BuildingType.HasValue)
            buildingsQueryable = buildingsQueryable.Where(u => u.BuildingType == query.BuildingType.Value);

        if (query.RepublicId.HasValue)
            buildingsQueryable = buildingsQueryable.Where(u => u.RegistrationAddress.RepublicId == query.RepublicId);

        if (query.ProvinceId.HasValue)
            buildingsQueryable = buildingsQueryable.Where(u => u.RegistrationAddress.ProvinceId == query.ProvinceId);

        if (query.CommunityId.HasValue)
            buildingsQueryable = buildingsQueryable.Where(u => u.RegistrationAddress.CommunityId == query.CommunityId);

        if (!string.IsNullOrWhiteSpace(query.StreetAndNumber))
            buildingsQueryable = buildingsQueryable.Where(u => u.RegistrationAddress.StreetAndNumber.Contains(query.StreetAndNumber));

        if (query.VerificationStatus != VerificationStatus.None)
            buildingsQueryable = buildingsQueryable.Where(u => u.VerificationStatus == query.VerificationStatus);

        return buildingsQueryable;
    }
 }
