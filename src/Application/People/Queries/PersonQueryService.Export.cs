using ArtsakhApp.Application._Common.Exports;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Helpers.Translation;
using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Application.People.Models.Queries;
using ArtsakhApp.Domain.Enums;
using OfficeOpenXml;

namespace ArtsakhApp.Application.People.Queries;
public partial class PersonQueryService
{
    public async Task<MemoryStream?> ExportPeopleByFilterAsync(GetPeopleByFilterQuery query, CancellationToken cancellationToken)
    {
        var peopleQueryable = BuildPeopleFilterQuery(query);

        var peopleList = await peopleQueryable
            .Select(p => new
            {
                IsUser = p.User != null,
                UserId = p.User != null ? p.User.Id : string.Empty,
                PersonId = p.Id,
                PhoneNumber = p.User != null ? p.User.UserName : null,
                Email = p.User != null ? p.User.Email : null,
                p.User,
                p.SocialCard,
                p.IsPreverified,
                p.IdentityDocumentType,
                p.IdentityDocumentNumber,
                p.Birthdate,
                p.VerificationStatus,
                p.PersonTranslations,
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
                DisableDate = p.User != null ? p.User.DisableDate : null,
                DisableReason = p.User != null ? p.User.DisableReason : null
            }).OrderByDescending(p => p.CreatedAt).ToListAsync(cancellationToken);

        if (peopleList == null || peopleList.Count == 0)
        {
            return null;
        }

        ExcelPackage excelPackage = new ExcelPackage();

        var worksheet = excelPackage.Workbook.Worksheets.Add("sheet");
        var headers = ExportHeadersProvider.GetHeaders(ExportType.People, query.ClientLanguage ?? Language.Hy);
        for (int i = 0; i < headers.Count; i++)
        {
            worksheet.Cells[1, i + 1].Value = headers[i];
        }

        int Y = 2;
        int x = 1;

        foreach (var item in peopleList)
        {
            string? languageToUse = null;
            Language headerLanguage = query.ClientLanguage ?? Language.Hy;

            if (query.Language.HasValue)
            {
                if (query.ShowBaseOnly == true && item.User != null)
                    languageToUse = LanguageHelper.ToCode(item.User.PreferredLanguage);
                else
                    languageToUse = LanguageHelper.ToCode((Language)query.Language);
            }
            else if (item.User != null)
            {
                languageToUse = LanguageHelper.ToCode(item.User.PreferredLanguage);
            }
            else if (item.User == null)
            {
                languageToUse = item.PersonTranslations.OrderBy(t => t.Created).FirstOrDefault()?.Language;
            }

            languageToUse ??= LanguageHelper.ToCode(Language.Hy);

            var fullName = TranslationHelper.GetFullName(item.PersonTranslations, languageToUse, true);

            worksheet.Cells[Y, 1].Value = x;
            worksheet.Cells[Y, 2].Value = fullName;
            worksheet.Cells[Y, 3].Value = item.SocialCard;
            worksheet.Cells[Y, 4].Value = item.IdentityDocumentNumber;
            worksheet.Cells[Y, 5].Value = item.Birthdate.ToString("dd/MM/yyyy");

            worksheet.Cells[Y, 6].Value = AddressHelper.FormatFullAddress(item.RegistrationAddress);

            worksheet.Cells[Y, 7].Value = item.Email;
            worksheet.Cells[Y, 8].Value = BooleanLocalizationHelper.ToLocalizedText(item.IsPreverified, headerLanguage);
            worksheet.Cells[Y, 9].Value = AuthorizationLocalizationHelper.ToLocalizedText(item.IsUser, headerLanguage);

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
