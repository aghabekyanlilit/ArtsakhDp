using ArtsakhApp.Application._Common.Exports;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.MovableProperties.Models.Queries;
using ArtsakhApp.Domain.Enums;
using OfficeOpenXml;

namespace ArtsakhApp.Application.MovableProperties;
public partial class MovablePropertyService
{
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
}
