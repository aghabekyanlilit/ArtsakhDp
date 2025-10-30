using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Exports;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Application.People.Models.Queries;
using ArtsakhApp.Application.PersonRelationships.Models.Queries;
using ArtsakhApp.Application.PersonRelationships.Models.Responses;
using ArtsakhApp.Application.PersonRelationships.Models.Responses.Base;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;
using OfficeOpenXml;

namespace ArtsakhApp.Application.PersonRelationships;
public partial class PersonRelationshipService
{
    public async Task<List<FamilyMemberResponse>> GetFamilyMembersAsync(CancellationToken cancellationToken)
    {
        var familyMembers = await context.PersonRelationships
            .AsNoTracking()
            .Where(r => r.FromPersonId == CurrentPersonId && r.ToPerson != null)
            .Select(r => new
            {
                r.RelationshipType,
                Person = r.ToPerson,
                Language = r.Language.ToString(),
                IsCreatedByCurrentUser = r.ToPerson.CreatedBy == currentUserService.Id,
                IsRegisteredUser = context.Users.Any(u => u.PersonId == r.ToPersonId)
            })
            .Select(x => new FamilyMemberResponse
            {
                Id = x.Person.Id,
                FirstName = x.Person.PersonTranslations
                    .Where(t => t.Language == x.Language)
                    .Select(t => t.FirstName)
                    .FirstOrDefault()
                    ?? x.Person.PersonTranslations.Select(t => t.FirstName).FirstOrDefault()
                    ?? string.Empty,

                LastName = x.Person.PersonTranslations
                    .Where(t => t.Language == x.Language)
                    .Select(t => t.LastName)
                    .FirstOrDefault()
                    ?? x.Person.PersonTranslations.Select(t => t.LastName).FirstOrDefault()
                    ?? string.Empty,

                Birthdate = x.Person.Birthdate,
                RelationshipType = x.RelationshipType,
                IsEditable = x.IsCreatedByCurrentUser && !x.IsRegisteredUser
            })
            .ToListAsync(cancellationToken);

        return familyMembers;
    }
    public async Task<FamilyMemberDetailResponse> GetFamilyMemberDetailByIdAsync(
        GetFamilyMemberDetailByIdQuery request,
        CancellationToken cancellationToken)
    {
        var fromPersonId = request.FromPersonId ?? CurrentPersonId;

        var relationship = await context.PersonRelationships
            .AsNoTracking()
            .Where(r => r.FromPersonId == fromPersonId && r.ToPersonId == request.ToPersonId)
            .Select(r => new
            {
                r.RelationshipType,
                r.Language
            })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException(nameof(PersonRelationship), request.ToPersonId);

        var baseDetails = await personQueryService.GetPersonFormDataByIdAsync(new GetPersonDetailBaseByIdQuery
        {
            PersonId = request.ToPersonId,
            Language = relationship.Language
        }, cancellationToken);

        return new FamilyMemberDetailResponse(baseDetails, relationship.RelationshipType);
    }

    public async Task<PaginatedList<FamilyHeadResponse>> GetFamilyHeadsAsync(
        GetFamilyHeadsByFilterQuery query,
        CancellationToken cancellationToken)
    {
        var langCode = query.Language.ToCode();

        var peopleQueryable = BuildFilteredPeopleQuery(query);

        var projectedQuery = peopleQueryable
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
                RegistrationAddress = new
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
                    p.RegistrationAddress.StreetAndNumber
                },
                CreatedAt = p.Created,
                FamilyMembersCount = p.RelationshipsFrom.Count(),
            });

        var people = await projectedQuery
            .OrderByDescending(p => p.CreatedAt)
            .PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);

        var familyHeads = people.Items.Select(p =>
        {
            var firstName = TranslationHelper.GetLocalizedValue(p.PersonTranslations, langCode, t => t.FirstName);
            var lastName = TranslationHelper.GetLocalizedValue(p.PersonTranslations, langCode, t => t.LastName);
            var middleName = TranslationHelper.GetLocalizedValue(p.PersonTranslations, langCode, t => t.MiddleName);
            var fullName = $"{lastName} {firstName} {middleName}".Trim();

            return new FamilyHeadResponse
            {
                PersonId = p.PersonId,
                FullName = fullName,
                PhoneNumber = p.PhoneNumber,
                Email = p.Email,
                SocialCard = p.SocialCard,
                IdentityDocumentType = p.IdentityDocumentType,
                IdentityDocumentNumber = p.IdentityDocumentNumber,
                Birthdate = p.Birthdate,
                VerificationStatus = p.VerificationStatus,
                RegistrationAddressResponse = new AddressResponse
                {
                    RepublicName = p.RegistrationAddress.RepublicName ?? "",
                    ProvinceName = p.RegistrationAddress.ProvinceName ?? "",
                    CommunityName = p.RegistrationAddress.CommunityName ?? "",
                    StreetAndNumber = p.RegistrationAddress.StreetAndNumber
                },
                FamilyMembersCount = p.FamilyMembersCount
            };
        }).ToList();

        return new PaginatedList<FamilyHeadResponse>(
            familyHeads,
            people.TotalCount,
            query.PageNumber,
            query.PageSize
        );
    }

    private IQueryable<Person> BuildFilteredPeopleQuery(GetFamilyHeadsByFilterQuery query)
    {
        var peopleQueryable = context.People
           .AsNoTracking()
           .Where(p => p.User != null)
           .Include(p => p.User)
           .Include(p => p.PersonTranslations)
           .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.PhoneNumber))
            peopleQueryable = peopleQueryable
                .Where(p => p.User != null && p.User.UserName!.Contains(query.PhoneNumber));

        if (!string.IsNullOrWhiteSpace(query.Email))
            peopleQueryable = peopleQueryable
                .Where(p => p.User != null && p.User.Email!.Contains(query.Email));

        if (!string.IsNullOrWhiteSpace(query.SocialCard))
            peopleQueryable = peopleQueryable
                .Where(p => p.SocialCard.Contains(query.SocialCard));

        if (query.IdentityDocumentType.HasValue)
            peopleQueryable = peopleQueryable
                .Where(p => p.IdentityDocumentType == query.IdentityDocumentType);

        if (!string.IsNullOrWhiteSpace(query.IdentityDocumentNumber))
            peopleQueryable = peopleQueryable
                .Where(p => p.IdentityDocumentNumber!.Contains(query.IdentityDocumentNumber));

        if (DateTime.TryParse(query.BirthdateStart, out var startDate))
            peopleQueryable = peopleQueryable
                .Where(p => p.Birthdate >= startDate.Date);

        if (DateTime.TryParse(query.BirthdateEnd, out var endDate))
            peopleQueryable = peopleQueryable
                .Where(p => p.Birthdate <= endDate.Date);

        if (query.RepublicId.HasValue)
            peopleQueryable = peopleQueryable
                .Where(p => p.RegistrationAddress.RepublicId == query.RepublicId);

        if (query.ProvinceId.HasValue)
            peopleQueryable = peopleQueryable
                .Where(p => p.RegistrationAddress.ProvinceId == query.ProvinceId);

        if (query.CommunityId.HasValue)
            peopleQueryable = peopleQueryable
                .Where(p => p.RegistrationAddress.CommunityId == query.CommunityId);

        if (!string.IsNullOrWhiteSpace(query.StreetAndNumber))
            peopleQueryable = peopleQueryable
                .Where(p => p.RegistrationAddress.StreetAndNumber.Contains(query.StreetAndNumber));

        if (!string.IsNullOrWhiteSpace(query.FirstName))
        {
            var lower = query.FirstName.Trim().ToLower();
            peopleQueryable = peopleQueryable
                .Where(p => p.PersonTranslations
                    .Any(t => t.FirstName.Trim().ToLower().Contains(lower)));
        }

        if (!string.IsNullOrWhiteSpace(query.LastName))
        {
            var lower = query.LastName.Trim().ToLower();
            peopleQueryable = peopleQueryable
                .Where(p => p.PersonTranslations
                    .Any(t => t.LastName.Trim().ToLower().Contains(lower)));
        }

        if (!string.IsNullOrWhiteSpace(query.MiddleName))
        {
            var lower = query.MiddleName.Trim().ToLower();
            peopleQueryable = peopleQueryable
                .Where(p => p.PersonTranslations
                    .Any(t => t.MiddleName.Trim().ToLower().Contains(lower)));
        }

        if (query.VerificationStatus.HasValue)
            peopleQueryable = peopleQueryable
                   .Where(p => p.VerificationStatus == query.VerificationStatus);

        if (query.MinFamilyMembersCount.HasValue)
        {
            peopleQueryable = peopleQueryable
                .Where(p => p.RelationshipsFrom.Count() >= query.MinFamilyMembersCount.Value);
        }

        if (query.MaxFamilyMembersCount.HasValue)
        {
            peopleQueryable = peopleQueryable
                .Where(p => p.RelationshipsFrom.Count() <= query.MaxFamilyMembersCount.Value);
        }

        return peopleQueryable;
    }


    public async Task<FamilyPageResponse> GetFamilyPageAsync(Guid? id, CancellationToken cancellationToken)
    {
        var personId = id ?? CurrentPersonId;
        var isOwnFamilyPage = id == null;
        bool hasEditPermission = false;
        if (!isOwnFamilyPage)
        {
            hasEditPermission = await permissionCheckerService.HasPermissionAsync(
                InformationType.Person,
                ActionType.Edit,
                cancellationToken);
        }

        var head = await context.People
            .AsNoTracking()
            .Where(p => p.Id == personId)
            .Select(p => new
            {
                p.Id,
                p.Birthdate,
                p.VerificationStatus,
                PreferredLanguage = p.User != null ? p.User.PreferredLanguage.ToString().ToLower() : null,
                Translations = p.PersonTranslations
            })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException(nameof(Person), personId);

        bool canEditOwnMembers = isOwnFamilyPage && head.VerificationStatus == VerificationStatus.Approved;

        var familyMembers = await context.PersonRelationships
             .AsNoTracking()
             .Where(r => r.FromPersonId == personId && r.ToPerson != null)
             .Select(r => new
             {
                 r.Id,
                 r.RelationshipType,
                 Person = r.ToPerson,
                 Language = r.Language.ToString().ToLower(),
                 IsCreatedByCurrentUser = r.ToPerson.CreatedBy == currentUserService.Id,
                 IsRegisteredUser = context.Users.Any(u => u.PersonId == r.ToPersonId)
             })
             .OrderByDescending(x => x.Person.Created)
             .Select(x => new
             {
                 x.Id,
                 x.RelationshipType,
                 x.Person,
                 x.Language,
                 x.IsRegisteredUser,
                 NotEditableReason = canEditOwnMembers
                ? (
                    x.IsRegisteredUser
                        ? NotEditableReason.AlreadyRegistered
                        : x.Person.VerificationStatus == VerificationStatus.InProgress
                            ? NotEditableReason.VerificationInProgress
                            : x.Person.VerificationStatus == VerificationStatus.UnderReview
                                ? NotEditableReason.VerificationUnderReview
                                : !x.IsCreatedByCurrentUser
                                    ? NotEditableReason.NotCreatedByCurrentUser
                                    : NotEditableReason.None
                  )
                : (hasEditPermission
                    ? NotEditableReason.None
                    : NotEditableReason.PermissionDenied)
             })
            .Select(x => new FamilyMemberResponse
            {
                Id = x.Person.Id,
                FirstName = x.Person.PersonTranslations
                    .Where(t => t.Language == x.Language)
                    .Select(t => t.FirstName)
                    .FirstOrDefault()
                    ?? x.Person.PersonTranslations.Select(t => t.FirstName).FirstOrDefault()
                    ?? string.Empty,

                LastName = x.Person.PersonTranslations
                    .Where(t => t.Language == x.Language)
                    .Select(t => t.LastName)
                    .FirstOrDefault()
                    ?? x.Person.PersonTranslations.Select(t => t.LastName).FirstOrDefault()
                    ?? string.Empty,
                Birthdate = x.Person.Birthdate,
                VerificationStatus = x.Person.VerificationStatus,
                PersonRelationshipId = x.Id,
                RelationshipType = x.RelationshipType,
                NotEditableReason = x.NotEditableReason,
                IsEditable = x.NotEditableReason == NotEditableReason.None,
                IsRegisteredUser = x.IsRegisteredUser
            })
            .ToListAsync(cancellationToken);

        var translation = head.Translations
            .FirstOrDefault(t => t.Language.ToString().ToLower() == head.PreferredLanguage);

        return new FamilyPageResponse
        {
            Head = new FamilyMemberBaseResponse
            {
                Id = head.Id,
                FirstName = translation?.FirstName ?? string.Empty,
                LastName = translation?.LastName ?? string.Empty,
                Birthdate = head.Birthdate,
                VerificationStatus = head.VerificationStatus
            },
            Members = familyMembers
        };
    }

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

    public async Task<List<FamilyParticipationResponse>> GetPersonFamilyParticipationsAsync(Guid? id, CancellationToken cancellationToken)
    {
        var personId = id ?? CurrentPersonId;

        var participations = await context.PersonRelationships
            .AsNoTracking()
            .Where(r => r.ToPersonId == personId && r.FromPerson != null)
            .Select(r => new
            {
                r.FromPersonId,
                r.RelationshipType,
                HeadPreferredLanguage = r.FromPerson.User != null
                    ? r.FromPerson.User.PreferredLanguage : Language.Hy,
                Translations = r.FromPerson.PersonTranslations
            })
            .ToListAsync(cancellationToken);

        var result = participations.Select(p =>
        {
            var langCode = p.HeadPreferredLanguage.ToCode(); 

            var firstName = TranslationHelper.GetLocalizedValue(p.Translations, langCode, t => t.FirstName);
            var lastName = TranslationHelper.GetLocalizedValue(p.Translations, langCode, t => t.LastName);
            var middleName = TranslationHelper.GetLocalizedValue(p.Translations, langCode, t => t.MiddleName);
            var fullName = $"{lastName} {firstName} {middleName}".Trim();

            return new FamilyParticipationResponse
            {
                HeadId = p.FromPersonId,
                HeadFullName = fullName,
                RelationshipType = p.RelationshipType
            };
        }).ToList();

        return result;
    }
}
