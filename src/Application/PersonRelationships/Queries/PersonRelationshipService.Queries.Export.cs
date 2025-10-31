using ArtsakhApp.Application._Common.Exports;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Application.PersonRelationships.Models.Queries;
using OfficeOpenXml;

namespace ArtsakhApp.Application.PersonRelationships;
public partial class PersonRelationshipService
{
    public async Task<MemoryStream?> ExportFamilyHeadsAsync(GetFamilyHeadsByFilterQuery query, CancellationToken cancellationToken)
    {
        var langCode = query.Language.ToCode();
        var peopleQueryable = BuildFilteredPeopleQuery(query);

        var peopleList = await peopleQueryable
            .Select(p => new
            {
                PersonId = p.Id,
                PhoneNumber = p.User != null ? p.User.UserName : null,
                Email = p.User != null ? p.User.Email : null,
                p.SocialCard,
                p.IdentityDocumentType,
                p.IdentityDocumentNumber,
                p.Birthdate,
                PersonTranslations = p.PersonTranslations.ToList(),
                p.VerificationStatus,
                RegistrationAddress = new AddressResponse
                {
                    RepublicName = p.RegistrationAddress!.Republic != null
                        ? p.RegistrationAddress.Republic.RepublicContents
                            .Where(rc => rc.Language == query.Language)
                            .Select(rc => rc.Name)
                            .FirstOrDefault()
                        : null,
                    ProvinceName = p.RegistrationAddress.Province != null
                        ? p.RegistrationAddress.Province.ProvinceContents
                            .Where(pc => pc.Language == query.Language)
                            .Select(pc => pc.Name)
                            .FirstOrDefault()
                        : null,
                    CommunityName = p.RegistrationAddress.Community != null
                        ? p.RegistrationAddress.Community.CommunityContents
                            .Where(cc => cc.Language == query.Language)
                            .Select(cc => cc.Name)
                            .FirstOrDefault()
                        : null,
                    StreetAndNumber = p.RegistrationAddress.StreetAndNumber
                },
                CreatedAt = p.Created,
                FamilyMembersCount = p.RelationshipsFrom.Count(),
            }).OrderByDescending(p => p.CreatedAt).ToListAsync(cancellationToken);

        if (peopleList == null || peopleList.Count == 0)
        {
            return null;
        }

        ExcelPackage excelPackage = new ExcelPackage();

        var worksheet = excelPackage.Workbook.Worksheets.Add("sheet");
        var headers = ExportHeadersProvider.GetHeaders(ExportType.FamilyHeads, query.Language);
        for (int i = 0; i < headers.Count; i++)
        {
            worksheet.Cells[1, i + 1].Value = headers[i];
        }

        int Y = 2;
        int x = 1;

        foreach (var item in peopleList)
        {
            var firstName = TranslationHelper.GetLocalizedValue(item.PersonTranslations, langCode, t => t.FirstName);
            var lastName = TranslationHelper.GetLocalizedValue(item.PersonTranslations, langCode, t => t.LastName);
            var middleName = TranslationHelper.GetLocalizedValue(item.PersonTranslations, langCode, t => t.MiddleName);
            var fullName = $"{lastName} {firstName} {middleName}".Trim();

            worksheet.Cells[Y, 1].Value = x;
            worksheet.Cells[Y, 2].Value = fullName;
            worksheet.Cells[Y, 3].Value = item.SocialCard;
            worksheet.Cells[Y, 4].Value = item.IdentityDocumentNumber;
            worksheet.Cells[Y, 5].Value = item.Birthdate.ToString("dd/MM/yyyy");

            worksheet.Cells[Y, 6].Value = AddressHelper.FormatFullAddress(item.RegistrationAddress);

            worksheet.Cells[Y, 7].Value = item.PhoneNumber;
            worksheet.Cells[Y, 8].Value = item.Email;
            worksheet.Cells[Y, 9].Value = item.VerificationStatus.ToLocalizedString(query.Language);
            worksheet.Cells[Y, 10].Value = item.FamilyMembersCount;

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
