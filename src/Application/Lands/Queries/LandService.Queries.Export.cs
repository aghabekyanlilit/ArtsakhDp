using ArtsakhApp.Application._Common.Exports;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Application.Lands.Models.Queries;
using ArtsakhApp.Domain.Enums;
using OfficeOpenXml;

namespace ArtsakhApp.Application.Lands;
public partial class LandService
{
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
}
