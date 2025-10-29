using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Exports;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application.LegalPeople.Models.Queries;
using ArtsakhApp.Application.LegalPeople.Models.Responses;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;
using OfficeOpenXml;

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

        var coOwners = coOwnersData.Select(a => new CoOwnerResponse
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
            OwnerFullName = TranslationHelper.GetLocalizedValue(legalPerson.OwnerTranslations, langCode, t => t.FirstName)
                        + " " +
                        TranslationHelper.GetLocalizedValue(legalPerson.OwnerTranslations, langCode, t => t.LastName),
            OwnerSocialCard = legalPerson.OwnerSocialCard,
            CoOwners = coOwners,
        };
    }

    public async Task<PaginatedList<LegalPersonInfoResponse>> GetAllPaginatedAsync(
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

    public async Task<List<CoOwnedLegalPersonResponse>> GetCoOwnedLegalPeopleAsync(
        GetCoOwnedLegalPeopleQuery query,
        CancellationToken cancellationToken)
    {
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
        var language = query.Language;
        var langCode = LanguageHelper.ToCode(language);
        var personId = query.PersonId;

        var coOwnedLegalIds = await context.AssetCoOwnerships
            .AsNoTracking()
            .Where(a => a.PersonId == personId && a.AssetType == AssetType.LegalPerson)
            .Select(a => a.AssetId)
            .Distinct()
            .ToListAsync(cancellationToken);

        if (coOwnedLegalIds.Count == 0)
            return [];

        var legalPeopleData = await context.LegalPeople
            .AsNoTracking()
            .Where(b => coOwnedLegalIds.Contains(b.Id))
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
                OwnerId = b.PersonId,
                OwnerTranslations = b.Person.PersonTranslations,
                OwnerSocialCard = b.Person.SocialCard,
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
                }).ToList()
            })
            .ToListAsync(cancellationToken);

        var coOwnersRaw = await context.AssetCoOwnerships
            .AsNoTracking()
            .Where(a => coOwnedLegalIds.Contains(a.AssetId) && a.AssetType == AssetType.LegalPerson)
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

        return [.. legalPeopleData.Select(b =>
        {
            var coOwners = coOwnersGrouped.TryGetValue(b.Id, out var value)
                ? value.ToList()
                : [];

            return new CoOwnedLegalPersonResponse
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
                Address = new AddressResponse
                {
                    Id = b.Address.Id,
                    RepublicName = b.Address.RepublicName,
                    ProvinceName = b.Address.ProvinceName,
                    CommunityName = b.Address.CommunityName,
                    StreetAndNumber = b.Address.StreetAndNumber
                },
                Owner = new OwnerResponse
                {
                    Id = b.OwnerId,
                    FullName = TranslationHelper.GetLocalizedValue(b.OwnerTranslations, langCode, t => t.FirstName) + " " +
                               TranslationHelper.GetLocalizedValue(b.OwnerTranslations, langCode, t => t.LastName),
                    SocialCard = b.OwnerSocialCard
                },
                CoOwners = coOwners
            };
        })];
    }

    public async Task<List<LegalPersonResponse>> GetFamilyLegalPeopleAsync(
        GetFamilyLegalPeopleQuery query,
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

        var legalPeopleData = await context.LegalPeople
            .AsNoTracking()
            .Where(b => familyIds.Contains(b.PersonId))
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
                b.Person.PersonTranslations,
                b.Person.SocialCard,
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
                CoOwners = context.AssetCoOwnerships
                    .Where(a => a.AssetId == b.Id && a.AssetType == AssetType.LegalPerson)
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


    public async Task<MemoryStream?> ExportLegalPeopleAsync(GetPaginatedLegalPeopleQuery query, CancellationToken cancellationToken)
    {
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
        var language = query.Language;
        var langCode = LanguageHelper.ToCode(language);

        var assetType = AssetType.LegalPerson;

        var legalPeopleQueryable = BuildLegalPeopleQuery(query);

        var legalPeopleList = await legalPeopleQueryable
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
                CoOwners = context.AssetCoOwnerships
                    .Where(a => a.AssetId == x.Id && a.AssetType == assetType)
                    .OrderBy(a => a.Created)
                    .Select(a => a.Person.SocialCard)
                    .ToList(),
            })
            .AsNoTracking().ToListAsync(cancellationToken);

        if (legalPeopleList == null || legalPeopleList.Count == 0)
        {
            return null;
        }

        ExcelPackage excelPackage = new ExcelPackage();

        var worksheet = excelPackage.Workbook.Worksheets.Add("sheet");
        var headers = ExportHeadersProvider.GetHeaders(ExportType.LegalPeople, query.Language);
        for (int i = 0; i < headers.Count; i++)
        {
            worksheet.Cells[1, i + 1].Value = headers[i];
        }

        int Y = 2;
        int x = 1;

        foreach (var item in legalPeopleList)
        {
            var ownerFullName = TranslationHelper.GetLocalizedValue(item.LegalPerson.Person.PersonTranslations, langCode, t => t.FirstName) + " " +
                            TranslationHelper.GetLocalizedValue(item.LegalPerson.Person.PersonTranslations, langCode, t => t.LastName);

            worksheet.Cells[Y, 1].Value = x;
            worksheet.Cells[Y, 2].Value = item.LegalPerson.Code;
            worksheet.Cells[Y, 3].Value = item.LegalPerson.Name;
            worksheet.Cells[Y, 4].Value = item.LegalPerson.OrganizationType;
            worksheet.Cells[Y, 5].Value = item.LegalPerson.RegistrationNumber;

            worksheet.Cells[Y, 6].Value = item.LegalPerson.TaxNumber;

            worksheet.Cells[Y, 7].Value = item.LegalPerson.RegistrationDate;
            worksheet.Cells[Y, 8].Value = item.LegalPerson.OwnershipPercentage;
            worksheet.Cells[Y, 9].Value = item.LegalPerson.LastYearTurnover;
            worksheet.Cells[Y, 10].Value = item.LegalPerson.AssetsValue;
            worksheet.Cells[Y, 11].Value = AddressHelper.FormatFullAddress(item.Address);

            worksheet.Cells[Y, 12].Value = ownerFullName;
            worksheet.Cells[Y, 13].Value = string.Join(", ", item.CoOwners);
            worksheet.Cells[Y, 14].Value = item.LegalPerson.VerificationStatus.ToLocalizedString(query.Language);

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

    private IQueryable<LegalPerson> BuildLegalPeopleQuery(GetPaginatedLegalPeopleQuery query)
    {
        var legalPeopleQueryable = context.LegalPeople
             .AsNoTracking()
             .Include(lp => lp.Person)
                .ThenInclude(p => p.PersonTranslations)
             .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Code))
            legalPeopleQueryable = legalPeopleQueryable.Where(u => u.Code!.Contains(query.Code));

        if (!string.IsNullOrWhiteSpace(query.Name))
            legalPeopleQueryable = legalPeopleQueryable.Where(u => u.Name!.Contains(query.Name));

        if (!string.IsNullOrWhiteSpace(query.TaxNumber))
            legalPeopleQueryable = legalPeopleQueryable.Where(u => u.TaxNumber!.Contains(query.TaxNumber));

        if (query.OrganizationType.HasValue)
            legalPeopleQueryable = legalPeopleQueryable.Where(u => u.OrganizationType == query.OrganizationType.Value);

        if (!string.IsNullOrWhiteSpace(query.RegistrationNumber))
            legalPeopleQueryable = legalPeopleQueryable.Where(u => u.RegistrationNumber!.Contains(query.RegistrationNumber));

        if (DateTime.TryParse(query.RegistrationDateStart, out var startDate))
            legalPeopleQueryable = legalPeopleQueryable.Where(u => u.RegistrationDate >= startDate.Date);

        if (DateTime.TryParse(query.RegistrationDateEnd, out var endDate))
            legalPeopleQueryable = legalPeopleQueryable.Where(u => u.RegistrationDate <= endDate.Date);

        if (query.MinOwnershipPercentage.HasValue)
            legalPeopleQueryable = legalPeopleQueryable.Where(x => x.OwnershipPercentage >= query.MinOwnershipPercentage.Value);

        if (query.MaxOwnershipPercentage.HasValue)
            legalPeopleQueryable = legalPeopleQueryable.Where(x => x.OwnershipPercentage <= query.MaxOwnershipPercentage.Value);

        if (query.RepublicId.HasValue)
            legalPeopleQueryable = legalPeopleQueryable.Where(u => u.Address.RepublicId == query.RepublicId);

        if (query.ProvinceId.HasValue)
            legalPeopleQueryable = legalPeopleQueryable.Where(u => u.Address.ProvinceId == query.ProvinceId);

        if (query.CommunityId.HasValue)
            legalPeopleQueryable = legalPeopleQueryable.Where(u => u.Address.CommunityId == query.CommunityId);

        if (!string.IsNullOrWhiteSpace(query.StreetAndNumber))
            legalPeopleQueryable = legalPeopleQueryable.Where(u => u.Address.StreetAndNumber.Contains(query.StreetAndNumber));

        if (query.VerificationStatus != VerificationStatus.None)
            legalPeopleQueryable = legalPeopleQueryable.Where(u => u.VerificationStatus == query.VerificationStatus);

        return legalPeopleQueryable;
    }
}
