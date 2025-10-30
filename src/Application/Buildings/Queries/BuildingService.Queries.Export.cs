using ArtsakhApp.Application._Common.Exports;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Application.Buildings.Models.Queries;
using ArtsakhApp.Domain.Enums;
using OfficeOpenXml;

namespace ArtsakhApp.Application.Buildings;
public partial class BuildingService
{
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
}
