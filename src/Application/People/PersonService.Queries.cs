using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application.FileMetadataEntries.Models.Responses;
using ArtsakhApp.Application.People.Models.Queries;
using ArtsakhApp.Application.People.Models.Responses;
using ArtsakhApp.Application.People.Models.Responses.Base;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People;
public partial class PersonService
{
    public async Task<PersonSearchMinimalResponse?> GetBySocialCardAsync(GetPersonBySocialCardQuery request, CancellationToken cancellationToken)
    {
        var langCode = LanguageHelper.ToCode(request.Language);

        var personData = await context.People
            .AsNoTracking()
            .Where(p => p.SocialCard == request.SocialCard)
            .Select(p => new
            {
                p.Id,
                p.Birthdate,
                Translations = p.PersonTranslations
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (personData == null)
            return null;

        var firstName = TranslationHelper.GetLocalizedValue(personData.Translations, langCode, t => t.FirstName);
        var lastName = TranslationHelper.GetLocalizedValue(personData.Translations, langCode, t => t.LastName);
        var middleName = TranslationHelper.GetLocalizedValue(personData.Translations, langCode, t => t.MiddleName);

        return new PersonSearchMinimalResponse
        {
            Id = personData.Id,
            FullName = MaskFullName(firstName, lastName, middleName),
            Birthdate = personData.Birthdate
        };
    }

    public async Task<PersonDetailResponse> GetPersonDetailByIdAsync(
       Guid? personId,
       Language? lang,
       CancellationToken cancellationToken)
    {
        personId ??= currentUserService.PersonId;

        if (personId == null)
            throw new NotFoundException(nameof(Person));

        var personData = await context.People
            .AsNoTracking()
            .Where(p => p.Id == personId)
            .Select(p => new
            {
                Person = p,
                p.PersonTranslations,
                PersonFileIds = p.PersonFiles
                    .Select(f => f.FileMetadataId).ToList(),
                p.RegistrationAddressId,
                p.ResidentialAddressId,
                BirthplaceAddressId = p.BirthplaceId,
                FallbackLanguage = p.RelationshipsTo
                    .Where(r => r.FromPersonId == personId)
                    .Select(r => r.Language)
                    .FirstOrDefault()
            })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException(nameof(Person), personId.Value);

        var fileMetas = await context.FileMetadataEntries
            .AsNoTracking()
            .Where(f => personData.PersonFileIds.Contains(f.Id))
            .Select(f => new FileMetadataResponse
            {
                Id = f.Id,
                Filename = f.Filename,
                Path = f.Path,
                FileSize = f.FileSize,
                Extenstion = f.Extenstion
            })
            .ToListAsync(cancellationToken);

        FileMetadataResponse? profilePhoto = null;
        var user = await context.Users
           .AsNoTracking()
           .Where(u => u.PersonId == personId)
           .Select(u => new
           {
               u.ProfilePhotoId,
               u.ProfilePhoto
           })
           .FirstOrDefaultAsync(cancellationToken);

        if (user?.ProfilePhoto != null)
        {
            var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
            profilePhoto = new FileMetadataResponse
            {
                Id = user.ProfilePhoto.Id,
                Filename = user.ProfilePhoto.Filename,
                Path = user.ProfilePhoto.Path,
                FileSize = user.ProfilePhoto.FileSize,
                Extenstion = user.ProfilePhoto.Extenstion,
                CopyPath = $"{copyPath}/{user.ProfilePhoto.Path}"
            };
        }

        async Task<AddressProjection?> LoadAddress(Guid? addressId)
        {
            if (addressId == null) return null;

            return await context.Addresses
                .AsNoTracking()
                .Where(x => x.Id == addressId.Value)
                .Select(x => new AddressProjection
                {
                    Id = x.Id,
                    StreetAndNumber = x.StreetAndNumber,
                    Republic = x.Republic == null ? null : new AddressPart
                    {
                        Id = x.Republic.Id,
                        Contents = x.Republic.RepublicContents.Select(c => new AddressContent
                        {
                            Name = c.Name,
                            Language = c.Language
                        })
                    },
                    Province = x.Province == null ? null : new AddressPart
                    {
                        Id = x.Province.Id,
                        Contents = x.Province.ProvinceContents.Select(c => new AddressContent
                        {
                            Name = c.Name,
                            Language = c.Language
                        })
                    },
                    Community = x.Community == null ? null : new AddressPart
                    {
                        Id = x.Community.Id,
                        Contents = x.Community.CommunityContents.Select(c => new AddressContent
                        {
                            Name = c.Name,
                            Language = c.Language
                        })
                    }
                })
                .FirstOrDefaultAsync(cancellationToken);
        }

        var registrationAddress = await LoadAddress(personData.RegistrationAddressId);
        var residentialAddress = await LoadAddress(personData.ResidentialAddressId);
        var birthplaceAddress = await LoadAddress(personData.BirthplaceAddressId);

        var resolvedLanguage = lang ?? personData.FallbackLanguage;
        var langCode = LanguageHelper.ToCode(resolvedLanguage);

        var response = MapBaseResponse(
            personData.Person,
            personData.PersonTranslations,
            fileMetas,
            resolvedLanguage);

        response.ProfilePhoto = profilePhoto;
        response.RegistrationAddressResponse = AddressMappingHelper.MapProjectedAddress(registrationAddress!, langCode);
        response.ResidentialAddressResponse = AddressMappingHelper.MapProjectedAddress(residentialAddress!, langCode);
        response.BirthplaceResponse = AddressMappingHelper.MapProjectedAddress(birthplaceAddress!, langCode);
        return response;
    }

    public async Task<PersonDetailBaseResponse> GetPersonDetailBaseByIdAsync(
        Guid personId,
        Language lang,
        CancellationToken cancellationToken)
    {
        var personData = await context.People
            .AsNoTracking()
            .Where(p => p.Id == personId)
            .Select(p => new
            {
                Person = p,
                p.PersonTranslations,
                PersonFileIds = p.PersonFiles
                    .Select(f => f.FileMetadataId).ToList(),
                p.RegistrationAddressId,
                p.RegistrationAddress,
                p.ResidentialAddressId,
                p.ResidentialAddress,
                p.BirthplaceId,
                p.Birthplace
            })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException(nameof(Person), personId);

        var fileMetas = await context.FileMetadataEntries
            .AsNoTracking()
            .Where(f => personData.PersonFileIds.Contains(f.Id))
            .Select(f => new FileMetadataResponse
            {
                Id = f.Id,
                Filename = f.Filename,
                Path = f.Path,
                FileSize = f.FileSize,
                Extenstion = f.Extenstion
            })
            .ToListAsync(cancellationToken);

        var langCode = LanguageHelper.ToCode(lang);

        var response = MapBaseResponse(
            personData.Person,
            personData.PersonTranslations,
            fileMetas,
            lang);

        response.RegistrationAddressResponse = MapAddress(personData.RegistrationAddress, personData.Person.RegistrationAddressId);
        response.ResidentialAddressResponse = MapAddress(personData.ResidentialAddress, personData.Person.ResidentialAddressId);
        response.BirthplaceResponse = MapAddress(personData.Birthplace, personData.Person.BirthplaceId);

        return response;
    }

    public async Task<CoOwnerResponse?> GetCoOwnerBySocialCardAsync(GetPersonBySocialCardQuery request, CancellationToken cancellationToken)
    {
        var peopleQueryable = context.People
            .AsNoTracking()
            .Include(p => p.PersonTranslations)
            .Where(p => p.SocialCard == request.SocialCard);

        if (DateTime.TryParse(request.Birthdate, out var birthdate))
        {
            peopleQueryable = peopleQueryable
                .Where(p => p.Birthdate == birthdate.Date);
        }

        var person = await peopleQueryable.FirstOrDefaultAsync(cancellationToken);

        if (person == null) return null;


        if (person == null) return null;

        var langCode = LanguageHelper.ToCode(request.Language);
        var fullName = TranslationHelper.GetLocalizedValue(person.PersonTranslations, langCode, t => t.FirstName) + " " +
                          NameHelper.GetLastNameInitial(TranslationHelper.GetLocalizedValue(person.PersonTranslations, langCode, t => t.LastName));

        return new CoOwnerResponse
        {
            Id = person.Id,
            FullName = fullName,
            SocialCard = person.SocialCard,
        };
    }

    private PersonDetailResponse MapBaseResponse(
        Person person,
        ICollection<PersonTranslation> translations,
        List<FileMetadataResponse> files,
        Language language)
    {
        var langCode = LanguageHelper.ToCode(language);
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();

        return new PersonDetailResponse
        {
            Language = language,
            FirstName = TranslationHelper.GetLocalizedValue(translations, langCode, t => t.FirstName),
            LastName = TranslationHelper.GetLocalizedValue(translations, langCode, t => t.LastName),
            MiddleName = TranslationHelper.GetLocalizedValue(translations, langCode, t => t.MiddleName),
            IsLocalCitizen = person.IsLocalCitizen,
            SocialCard = person.SocialCard,
            Birthdate = person.Birthdate,
            IdentityDocumentType = person.IdentityDocumentType,
            IdentityDocumentNumber = person.IdentityDocumentNumber,
            DocumentIssueDate = person.DocumentIssueDate,
            DocumentExpiryDate = person.DocumentExpiryDate,
            DocumentIssuer = person.DocumentIssuer,
            Gender = person.Gender,
            AddressMatches = person.AddressMatches,
            Education = person.Education,
            Degree = person.Degree,
            Profession = person.Profession,
            Occupation = person.Occupation,
            StudyInstitution = person.StudyInstitution,
            HealthCondition = person.HealthCondition,
            DependentsCount = person.DependentsCount,
            IsWillingToReturnToHomeland = person.IsWillingToReturnToHomeland,
            ReturnToHomelandComment = person.ReturnToHomelandComment,
            NeedsFinancialAssistance = person.NeedsFinancialAssistance,
            FinancialAssistanceNeedComment = person.FinancialAssistanceNeedComment,
            IsWillingToProvideFinancialAssistance = person.IsWillingToProvideFinancialAssistance,
            FinancialAssistanceOfferComment = person.FinancialAssistanceOfferComment,
            HasPropertyInArtsakh = person.HasPropertyInArtsakh,
            RegistrationAddressResponse = MapAddress(person.RegistrationAddress, person.RegistrationAddressId),
            VerificationStatus = person.VerificationStatus,
            TribeName = person.TribeName,
            PersonFiles = files.Select(f => new FileMetadataResponse
            {
                Id = f.Id,
                Filename = f.Filename,
                Path = f.Path,
                FileSize = f.FileSize,
                Extenstion = f.Extenstion,
                CopyPath = $"{copyPath}/{f.Path}"
            }).ToList(),
            PersonTranslations = translations.Select(t => new PersonTranslationResponse
            {
                Language = LanguageHelper.FromCode(t.Language),
                FirstName = t.FirstName,
                LastName = t.LastName,
                MiddleName = t.MiddleName
            }).ToList(),
        };
    }

    public async Task<PersonDetailResponse> GetPersonProfileAsync(CancellationToken cancellationToken)
    {
        var personId = currentUserService.PersonId;
        var personData = await context.People
           .AsNoTracking()
           .Where(p => p.Id == personId)
           .Select(p => new
           {
               Person = p,
               Translations = p.PersonTranslations,
               Files = p.PersonFiles
               .Select(f => new FileMetadataResponse
               {
                   Id = f.FileMetadata.Id,
                   Filename = f.FileMetadata.Filename,
                   Path = f.FileMetadata.Path,
                   FileSize = f.FileMetadata.FileSize,
                   Extenstion = f.FileMetadata.Extenstion
               }).ToList(),
               p.RegistrationAddress,
               p.ResidentialAddress,
               p.Birthplace
           })
           .FirstOrDefaultAsync(cancellationToken);

        if (personData == null)
            throw new NotFoundException(nameof(Person), personId!);

        var user = await context.Users
           .AsNoTracking()
           .FirstOrDefaultAsync(u => u.PersonId == personId, cancellationToken);

        var preferredLang = user?.PreferredLanguage;

        var response = MapBaseResponse(
            personData.Person,
            personData.Translations,
            personData.Files,
            preferredLang ?? Language.Hy
        );

        response.RegistrationAddressResponse = MapAddress(personData.RegistrationAddress, personData.Person.RegistrationAddressId);
        response.ResidentialAddressResponse = MapAddress(personData.ResidentialAddress, personData.Person.ResidentialAddressId);
        response.BirthplaceResponse = MapAddress(personData.Birthplace, personData.Person.BirthplaceId);

        return response;
    }

    private static AddressResponse? MapAddress(Address? address, Guid? addressId)
    {
        return address == null
            ? null
            : new AddressResponse
        {
            Id = addressId ?? Guid.Empty,
            RepublicId = address.RepublicId,
            ProvinceId = address.ProvinceId,
            CommunityId = address.CommunityId,
            StreetAndNumber = address.StreetAndNumber
        };
    }

    public async Task<PersonTranslationsResponse> GetPersonTranslationsAsync(Guid personId, CancellationToken cancellationToken)
    {
        var person = await context.People
            .AsNoTracking()
            .Include(p => p.PersonTranslations)
            .FirstOrDefaultAsync(p => p.Id == personId, cancellationToken) 
            ?? throw new NotFoundException(nameof(Person), personId);

        var user = await context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.PersonId == personId, cancellationToken);

        var preferredLanguage = user?.PreferredLanguage
                                    ?? person.PersonTranslations
                                             .OrderBy(t => t.Created)
                                             .Select(t => LanguageHelper.FromCode(t.Language))
                                             .FirstOrDefault();

        var translations = person.PersonTranslations
             .Select(t => new PersonTranslationResponse
             {
                 Language = LanguageHelper.FromCode(t.Language),
                 FirstName = t.FirstName,
                 MiddleName = t.MiddleName,
                 LastName = t.LastName
             })
             .OrderBy(t => t.Language)
             .ToList();

        return new PersonTranslationsResponse
        {
            PreferredLanguage = preferredLanguage,
            Translations = translations
        };
    }

    public async Task<PaginatedList<PersonResponse>> GetPeopleByFilterAsync(
       GetPeopleByFilterQuery query,
       CancellationToken cancellationToken)
    {
        var peopleQueryable = from person in context.People
                              join user in context.Users on person.Id equals user.PersonId into personUsers
                              from user in personUsers.DefaultIfEmpty()
                              join ep in context.EmployeeProfiles on user.Id equals ep.UserId into epGroup
                              from employeeProfile in epGroup.DefaultIfEmpty()
                              join userRole in context.AspNetUserRoles on user.Id equals userRole.UserId into userRoles
                              from userRole in userRoles.DefaultIfEmpty()
                              join role in context.AspNetRoles on userRole.RoleId equals role.Id into roles
                              from role in roles.DefaultIfEmpty()
                              where employeeProfile == null
                                    && (role == null || role.Name != Roles.SuperAdmin)
                                    && (query.IsDisabled
                                        ? (user != null && user.DisableDate != null)
                                        : (user == null || user.DisableDate == null))
                                    && !(user == null && !person.RelationshipsTo.Any() && person.AssetCoOwnerships.Any())
                              select new { person, user };

        peopleQueryable = peopleQueryable.AsNoTracking();

        if (query.Status.HasValue)
            peopleQueryable = peopleQueryable
                .Where(p => p.person.VerificationStatus == query.Status.Value);

        if (!string.IsNullOrWhiteSpace(query.PhoneNumber))
            peopleQueryable = peopleQueryable
                .Where(p => p.user != null && p.user.UserName!.Contains(query.PhoneNumber));

        if (!string.IsNullOrWhiteSpace(query.Email))
            peopleQueryable = peopleQueryable
                .Where(p => p.user != null && p.user.Email!.Contains(query.Email));

        if (!string.IsNullOrWhiteSpace(query.SocialCard))
            peopleQueryable = peopleQueryable
                .Where(p => p.person.SocialCard.Contains(query.SocialCard));

        if (query.IdentityDocumentType.HasValue)
            peopleQueryable = peopleQueryable
                .Where(p => p.person.IdentityDocumentType == query.IdentityDocumentType);

        if (!string.IsNullOrWhiteSpace(query.IdentityDocumentNumber))
            peopleQueryable = peopleQueryable
                .Where(p => p.person.IdentityDocumentNumber!.Contains(query.IdentityDocumentNumber));

        if (DateTime.TryParse(query.BirthdateStart, out var startDate))
            peopleQueryable = peopleQueryable
                .Where(p => p.person.Birthdate >= startDate.Date);

        if (DateTime.TryParse(query.BirthdateEnd, out var endDate))
            peopleQueryable = peopleQueryable
                .Where(p => p.person.Birthdate <= endDate.Date);

        if (query.RepublicId.HasValue)
            peopleQueryable = peopleQueryable
                .Where(p => p.person.RegistrationAddress.RepublicId == query.RepublicId);

        if (query.ProvinceId.HasValue)
            peopleQueryable = peopleQueryable
                .Where(p => p.person.RegistrationAddress.ProvinceId == query.ProvinceId);

        if (query.CommunityId.HasValue)
            peopleQueryable = peopleQueryable
                .Where(p => p.person.RegistrationAddress.CommunityId == query.CommunityId);

        if (!string.IsNullOrWhiteSpace(query.StreetAndNumber))
            peopleQueryable = peopleQueryable
                .Where(p => p.person.RegistrationAddress.StreetAndNumber.Contains(query.StreetAndNumber));

        if (!string.IsNullOrWhiteSpace(query.FirstName))
        {
            var lower = query.FirstName.Trim().ToLower();
            peopleQueryable = peopleQueryable
                .Where(p => p.person.PersonTranslations
                    .Any(t => t.FirstName.Trim().ToLower().Contains(lower)));
        }

        if (!string.IsNullOrWhiteSpace(query.LastName))
        {
            var lower = query.LastName.Trim().ToLower();
            peopleQueryable = peopleQueryable
                .Where(p => p.person.PersonTranslations
                    .Any(t => t.LastName.Trim().ToLower().Contains(lower)));
        }

        if (!string.IsNullOrWhiteSpace(query.MiddleName))
        {
            var lower = query.MiddleName.Trim().ToLower();
            peopleQueryable = peopleQueryable
                .Where(p => p.person.PersonTranslations
                    .Any(t => t.MiddleName.Trim().ToLower().Contains(lower)));
        }

        if (query.IsUser.HasValue)
        {
            peopleQueryable = query.IsUser.Value ? peopleQueryable.Where(p => p.user != null) : peopleQueryable.Where(p => p.user == null);
        }

        if (query.Language.HasValue)
        {
            if (query.ShowBaseOnly == true)
                peopleQueryable = peopleQueryable.Where(p => p.user != null && p.user.PreferredLanguage == query.Language);
            else
                peopleQueryable = peopleQueryable.Where(p => p.person.PersonTranslations.Any(t => t.Language == LanguageHelper.ToCode((Language)query.Language)));
        }

        var projectedQuery = peopleQueryable
            .Select(p => new
            {
                IsUser = p.user != null,
                UserId = p.user != null ? p.user.Id : string.Empty,
                PersonId = p.person.Id,
                PhoneNumber = p.user != null ? p.user.UserName : null,
                Email = p.user != null ? p.user.Email : null,
                User = p.user,
                p.person.SocialCard,
                p.person.IsPreverified,
                p.person.IdentityDocumentType,
                p.person.IdentityDocumentNumber,
                p.person.Birthdate,
                p.person.VerificationStatus,
                Translations = p.person.PersonTranslations,
                RegistrationAddress = new
                {
                    RepublicContents = p.person.RegistrationAddress!.Republic != null
                        ? p.person.RegistrationAddress.Republic.RepublicContents
                        : null,
                    ProvinceContents = p.person.RegistrationAddress.Province != null
                        ? p.person.RegistrationAddress.Province.ProvinceContents
                        : null,
                    CommunityContents = p.person.RegistrationAddress.Community != null
                        ? p.person.RegistrationAddress.Community.CommunityContents
                        : null,
                    p.person.RegistrationAddress.StreetAndNumber
                },
                CreatedAt = p.person.Created,
                DisableDate = p.user != null ? p.user.DisableDate : null,
                DisableReason = p.user != null ? p.user.DisableReason : null
            });

        var people = await projectedQuery
            .OrderByDescending(p => p.CreatedAt)
            .PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);

        var customers = people.Items.Select(p =>
        {
            string? languageToUse = null;

            if (query.Language.HasValue)
            {
                if (query.ShowBaseOnly == true && p.User != null)
                    languageToUse = LanguageHelper.ToCode(p.User.PreferredLanguage);
                else
                    languageToUse = LanguageHelper.ToCode((Language)query.Language);
            }
            else if (p.User != null)
            {
                languageToUse = LanguageHelper.ToCode(p.User.PreferredLanguage);
            }

            var translation = languageToUse != null
                ? p.Translations.FirstOrDefault(t => t.Language == languageToUse)
                : p.Translations.FirstOrDefault();

            var fullName = translation != null
                ? $"{translation.LastName} {translation.FirstName} {translation.MiddleName}".Trim()
                : string.Empty;

            string? republicName = languageToUse != null
               ? p.RegistrationAddress.RepublicContents?.FirstOrDefault(rc => rc.Language == LanguageHelper.FromCode(languageToUse))?.Name
               : p.RegistrationAddress.RepublicContents?.FirstOrDefault()?.Name;

            string? provinceName = languageToUse != null
                ? p.RegistrationAddress.ProvinceContents?.FirstOrDefault(pc => pc.Language == LanguageHelper.FromCode(languageToUse))?.Name
                : p.RegistrationAddress.ProvinceContents?.FirstOrDefault()?.Name;

            string? communityName = languageToUse != null
                ? p.RegistrationAddress.CommunityContents?.FirstOrDefault(cc => cc.Language == LanguageHelper.FromCode(languageToUse))?.Name
                : p.RegistrationAddress.CommunityContents?.FirstOrDefault()?.Name;

            return new PersonResponse
            {
                IsUser = p.IsUser,
                UserId = p.UserId,
                PersonId = p.PersonId,
                FullName = fullName,
                PhoneNumber = p.PhoneNumber,
                Email = p.Email,
                SocialCard = p.SocialCard,
                IsPreverified = p.IsPreverified,
                IdentityDocumentType = p.IdentityDocumentType,
                IdentityDocumentNumber = p.IdentityDocumentNumber,
                Birthdate = p.Birthdate,
                RegistrationAddressResponse = new AddressResponse
                {
                    RepublicName = republicName ?? "",
                    ProvinceName = provinceName ?? "",
                    CommunityName = communityName ?? "",
                    StreetAndNumber = p.RegistrationAddress.StreetAndNumber
                },
                Status = p.VerificationStatus,
                DisableDate = p.DisableDate,
                DisableReason = p.DisableReason
            };
        }).ToList();

        return new PaginatedList<PersonResponse>(
            customers,
            people.TotalCount,
            query.PageNumber,
            query.PageSize
        );
    }

    public async Task<PaginatedList<PersonForNotificationResponse>> GetPeopleForNotificationAsync(
        GetPeopleForNotificationQuery query, 
        CancellationToken cancellationToken)
    {
        var langCode = query.Language.ToCode();
        var usersQueryable = GetUsersForNotification(query);

        var projectedQuery = usersQueryable
         .Select(u => new
         {
             u.PersonId,
             u.UserName,
             u.Email,
             u.Person.SocialCard,
             u.Person.Birthdate,
             u.Person.VerificationStatus,
             PersonTranslations = u.Person.PersonTranslations.ToList(),
             RegistrationAddress = new
             {
                 RepublicName = u.Person.RegistrationAddress!.Republic != null
                    ? u.Person.RegistrationAddress.Republic.RepublicContents
                        .Where(rc => rc.Language == query.Language)
                        .Select(rc => rc.Name)
                        .FirstOrDefault()
                    : null,
                 ProvinceName = u.Person.RegistrationAddress.Province != null
                    ? u.Person.RegistrationAddress.Province.ProvinceContents
                        .Where(pc => pc.Language == query.Language)
                        .Select(pc => pc.Name)
                        .FirstOrDefault()
                    : null,
                 CommunityName = u.Person.RegistrationAddress.Community != null
                    ? u.Person.RegistrationAddress.Community.CommunityContents
                        .Where(cc => cc.Language == query.Language)
                        .Select(cc => cc.Name)
                        .FirstOrDefault()
                    : null,
                 StreetAndNumber = u.Person.RegistrationAddress != null ? u.Person.RegistrationAddress.StreetAndNumber : null
             },
             ResidentialAddress = new
             {
                 RepublicName = u.Person.ResidentialAddress!.Republic != null
                    ? u.Person.ResidentialAddress.Republic.RepublicContents
                        .Where(rc => rc.Language == query.Language)
                        .Select(rc => rc.Name)
                        .FirstOrDefault()
                    : null,
                 ProvinceName = u.Person.ResidentialAddress.Province != null
                    ? u.Person.ResidentialAddress.Province.ProvinceContents
                        .Where(pc => pc.Language == query.Language)
                        .Select(pc => pc.Name)
                        .FirstOrDefault()
                    : null,
                 CommunityName = u.Person.ResidentialAddress.Community != null
                    ? u.Person.ResidentialAddress.Community.CommunityContents
                        .Where(cc => cc.Language == query.Language)
                        .Select(cc => cc.Name)
                        .FirstOrDefault()
                    : null,
                 StreetAndNumber = u.Person.ResidentialAddress != null ? u.Person.ResidentialAddress.StreetAndNumber : null
             },
             Birthplace = new
             {
                 RepublicName = u.Person.Birthplace!.Republic != null
                    ? u.Person.Birthplace.Republic.RepublicContents
                        .Where(rc => rc.Language == query.Language)
                        .Select(rc => rc.Name)
                        .FirstOrDefault()
                    : null,
                 ProvinceName = u.Person.Birthplace.Province != null
                    ? u.Person.Birthplace.Province.ProvinceContents
                        .Where(pc => pc.Language == query.Language)
                        .Select(pc => pc.Name)
                        .FirstOrDefault()
                    : null,
                 CommunityName = u.Person.Birthplace.Community != null
                    ? u.Person.Birthplace.Community.CommunityContents
                        .Where(cc => cc.Language == query.Language)
                        .Select(cc => cc.Name)
                        .FirstOrDefault()
                    : null,
                 StreetAndNumber = u.Person.Birthplace != null ? u.Person.Birthplace.StreetAndNumber : null
             },
             u.CreatedAt
         });

        var users = await projectedQuery
            .OrderByDescending(u => u.CreatedAt)
            .PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);

        var customers = users.Items.Select(user =>
        {
            var firstName = TranslationHelper.GetLocalizedValue(user.PersonTranslations, langCode, t => t.FirstName);
            var lastName = TranslationHelper.GetLocalizedValue(user.PersonTranslations, langCode, t => t.LastName);
            var middleName = TranslationHelper.GetLocalizedValue(user.PersonTranslations, langCode, t => t.MiddleName);
            var fullName = $"{lastName} {firstName} {middleName}".Trim();

            return new PersonForNotificationResponse
            {
                PersonId = user.PersonId ?? Guid.Empty,
                FullName = fullName,
                PhoneNumber = user.UserName,
                Email = user.Email,
                SocialCard = user.SocialCard,
                Birthdate = user.Birthdate,
                RegistrationAddressResponse = new AddressResponse
                {
                    RepublicName = user.RegistrationAddress.RepublicName ?? "",
                    ProvinceName = user.RegistrationAddress.ProvinceName ?? "",
                    CommunityName = user.RegistrationAddress.CommunityName ?? "",
                    StreetAndNumber = user.RegistrationAddress.StreetAndNumber
                },
                ResidentialAddressResponse = new AddressResponse
                {
                    RepublicName = user.ResidentialAddress.RepublicName ?? "",
                    ProvinceName = user.ResidentialAddress.ProvinceName ?? "",
                    CommunityName = user.ResidentialAddress.CommunityName ?? "",
                    StreetAndNumber = user.ResidentialAddress.StreetAndNumber
                },
                BirthplaceResponse = new AddressResponse
                {
                    RepublicName = user.Birthplace.RepublicName ?? "",
                    ProvinceName = user.Birthplace.ProvinceName ?? "",
                    CommunityName = user.Birthplace.CommunityName ?? "",
                    StreetAndNumber = user.Birthplace.StreetAndNumber
                },
                Status = user.VerificationStatus,
            };
        }).ToList();

        return new PaginatedList<PersonForNotificationResponse>(
            customers,
            users.TotalCount,
            query.PageNumber,
            query.PageSize
        );
    }

    private static string MaskFullName(string? firstName, string? lastName, string? middleName)
    {
        static string Mask(string? namePart)
        {
            if (string.IsNullOrWhiteSpace(namePart))
                return string.Empty;

            if (namePart.Length == 1)
                return namePart;

            return $"{namePart[0]}*****{namePart[^1]}";
        }

        var parts = new[] { firstName, lastName, middleName }
            .Select(Mask)
            .Where(m => !string.IsNullOrEmpty(m));

        return string.Join(" ", parts);
    }
    
     public IQueryable<User> GetUsersForNotification(GetPeopleForNotificationQuery query)
     {
        var usersQueryable =
            from user in context.Users
            where user.DisableDate == null
                  && user.EmployeeProfile == null
                  && !context.AspNetUserRoles
                             .Where(r => r.UserId == user.Id)
                             .Join(context.AspNetRoles,
                                   ur => ur.RoleId,
                                   role => role.Id,
                                   (ur, role) => role.Name)
                             .Any(roleName => roleName == Roles.SuperAdmin)
            select user;

        usersQueryable = usersQueryable.AsNoTracking();

        if (query.Status.HasValue)
            usersQueryable = usersQueryable.Where(u => u.Person.VerificationStatus == query.Status.Value);

        if (DateTime.TryParse(query.BirthdateStart, out var startDate))
            usersQueryable = usersQueryable.Where(u => u.Person.Birthdate >= startDate.Date);

        if (DateTime.TryParse(query.BirthdateEnd, out var endDate))
            usersQueryable = usersQueryable.Where(u => u.Person.Birthdate <= endDate.Date);

        if (query.Gender.HasValue)
            usersQueryable = usersQueryable.Where(u => u.Person.Gender == query.Gender);

        if (query.RegistrationAddressRepublicId.HasValue)
            usersQueryable = usersQueryable.Where(u => u.Person.RegistrationAddress.RepublicId == query.RegistrationAddressRepublicId);

        if (query.RegistrationAddressProvinceId.HasValue)
            usersQueryable = usersQueryable.Where(u => u.Person.RegistrationAddress.ProvinceId == query.RegistrationAddressProvinceId);

        if (query.RegistrationAddressCommunityId.HasValue)
            usersQueryable = usersQueryable.Where(u => u.Person.RegistrationAddress.CommunityId == query.RegistrationAddressCommunityId);

        if (query.ResidentialAddressRepublicId.HasValue)
            usersQueryable = usersQueryable.Where(u => u.Person.ResidentialAddress.RepublicId == query.ResidentialAddressRepublicId);

        if (query.ResidentialAddressProvinceId.HasValue)
            usersQueryable = usersQueryable.Where(u => u.Person.ResidentialAddress.ProvinceId == query.ResidentialAddressProvinceId);

        if (query.ResidentialAddressCommunityId.HasValue)
            usersQueryable = usersQueryable.Where(u => u.Person.ResidentialAddress.CommunityId == query.ResidentialAddressCommunityId);

        if (query.BirthplaceRepublicId.HasValue)
            usersQueryable = usersQueryable.Where(u => u.Person.Birthplace.RepublicId == query.BirthplaceRepublicId);

        if (query.BirthplaceProvinceId.HasValue)
            usersQueryable = usersQueryable.Where(u => u.Person.Birthplace.ProvinceId == query.BirthplaceProvinceId);

        if (query.BirthplaceCommunityId.HasValue)
            usersQueryable = usersQueryable.Where(u => u.Person.Birthplace.CommunityId == query.BirthplaceCommunityId);

        return usersQueryable;
    }

    public async Task<PaginatedList<NonLocalCitizenResponse>> GetNonLocalCitizensAsync(
         GetNonLocalCitizensQuery query,
         CancellationToken cancellationToken)
    {
        var peopleQueryable = context.People
            .AsNoTracking()
            .Where(p => p.IsLocalCitizen == false)
            .AsQueryable();


        //var peopleQueryable = from person in context.People
        //                      join user in context.Users on person.Id equals user.PersonId into personUsers
        //                      from user in personUsers.DefaultIfEmpty()
        //                      join ep in context.EmployeeProfiles on user.Id equals ep.UserId into epGroup
        //                      from employeeProfile in epGroup.DefaultIfEmpty()
        //                      join userRole in context.AspNetUserRoles on user.Id equals userRole.UserId into userRoles
        //                      from userRole in userRoles.DefaultIfEmpty()
        //                      join role in context.AspNetRoles on userRole.RoleId equals role.Id into roles
        //                      from role in roles.DefaultIfEmpty()
        //                      where employeeProfile == null
        //                            && (role == null || role.Name != Roles.SuperAdmin)
        //                            && (query.IsDisabled
        //                                ? (user != null && user.DisableDate != null)
        //                                : (user == null || user.DisableDate == null))
        //                      select new { person, user };

        //peopleQueryable = peopleQueryable.AsNoTracking();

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

        var projectedQuery = peopleQueryable
            .Select(p => new
            {
                IsUser = p.User != null,
                UserId = p.User != null ? p.User.Id : string.Empty,
                PersonId = p.Id,
                PhoneNumber = p.User != null ? p.User.UserName : null,
                Email = p.User != null ? p.User.Email : null,
                User = p.User,
                p.SocialCard,
                p.IsPreverified,
                p.IdentityDocumentType,
                p.IdentityDocumentNumber,
                p.Birthdate,
                p.VerificationStatus,
                Translations = p.PersonTranslations,
                p.RelationshipsFrom,
                RegistrationAddress = new
                {
                    RepublicContents = p.RegistrationAddress!.Republic != null
                        ? p.RegistrationAddress.Republic.RepublicContents
                        : null,
                    ProvinceContents = p.RegistrationAddress.Province != null
                        ? p.RegistrationAddress.Province.ProvinceContents
                        : null,
                    CommunityContents = p.RegistrationAddress.Community != null
                        ? p.RegistrationAddress.Community.CommunityContents
                        : null,
                    p.RegistrationAddress.StreetAndNumber
                },
                CreatedAt = p.Created,
                DisableDate = p.User != null ? p.User.DisableDate : null,
                DisableReason = p.User != null ? p.User.DisableReason : null
            });

        var people = await projectedQuery
            .OrderByDescending(p => p.CreatedAt)
            .PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);

        var customers = people.Items.Select(p =>
        {
            string? languageToUse = LanguageHelper.ToCode((Language)query.Language);

            var translation = languageToUse != null
                ? p.Translations.FirstOrDefault(t => t.Language == languageToUse)
                : p.Translations.FirstOrDefault();

            var fullName = translation != null
                ? $"{translation.LastName} {translation.FirstName} {translation.MiddleName}".Trim()
                : string.Empty;

            string? republicName = languageToUse != null
               ? p.RegistrationAddress.RepublicContents?.FirstOrDefault(rc => rc.Language == LanguageHelper.FromCode(languageToUse))?.Name
               : p.RegistrationAddress.RepublicContents?.FirstOrDefault()?.Name;

            string? provinceName = languageToUse != null
                ? p.RegistrationAddress.ProvinceContents?.FirstOrDefault(pc => pc.Language == LanguageHelper.FromCode(languageToUse))?.Name
                : p.RegistrationAddress.ProvinceContents?.FirstOrDefault()?.Name;

            string? communityName = languageToUse != null
                ? p.RegistrationAddress.CommunityContents?.FirstOrDefault(cc => cc.Language == LanguageHelper.FromCode(languageToUse))?.Name
                : p.RegistrationAddress.CommunityContents?.FirstOrDefault()?.Name;

            PersonType personType;
            if (p.User != null)
                personType = PersonType.User;
            else if (p.User == null && p.RelationshipsFrom.Any())
                personType = PersonType.FamilyMember;
            else
                personType = PersonType.CoOwner;

            return new NonLocalCitizenResponse
            {
                PersonId = p.PersonId,
                FullName = fullName,
                PhoneNumber = p.PhoneNumber,
                Email = p.Email,
                SocialCard = p.SocialCard,
                IsPreverified = p.IsPreverified,
                IdentityDocumentType = p.IdentityDocumentType,
                IdentityDocumentNumber = p.IdentityDocumentNumber,
                Birthdate = p.Birthdate,
                RegistrationAddressResponse = new AddressResponse
                {
                    RepublicName = republicName ?? "",
                    ProvinceName = provinceName ?? "",
                    CommunityName = communityName ?? "",
                    StreetAndNumber = p.RegistrationAddress.StreetAndNumber
                },
                Status = p.VerificationStatus,
                PersonType = personType
            };
        }).ToList();

        return new PaginatedList<NonLocalCitizenResponse>(
            customers,
            people.TotalCount,
            query.PageNumber,
            query.PageSize
        );
    }
}

