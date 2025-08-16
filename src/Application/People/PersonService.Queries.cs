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

        var firstName = TranslationHelper.GetLocalizedValue(personData.Translations, langCode, t => t.Firstname);
        var lastName = TranslationHelper.GetLocalizedValue(personData.Translations, langCode, t => t.Lastname);
        var middleName = TranslationHelper.GetLocalizedValue(personData.Translations, langCode, t => t.Middlename);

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
                    .Where(pf => pf.FileType != PersonFileType.ProfilePhoto)
                    .Select(f => f.FileMetadataId).ToList(),
                ProfilePhotoId = p.PersonFiles
                    .Where(pf => pf.FileType == PersonFileType.ProfilePhoto)
                    .Select(f => f.FileMetadataId)
                    .FirstOrDefault(),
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
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();

        if (personData.ProfilePhotoId != Guid.Empty)
        {
            profilePhoto = await context.FileMetadataEntries
                .AsNoTracking()
                .Where(f => f.Id == personData.ProfilePhotoId)
                .Select(f => new FileMetadataResponse
                {
                    Id = f.Id,
                    Filename = f.Filename,
                    Path = f.Path,
                    FileSize = f.FileSize,
                    Extenstion = f.Extenstion,
                    CopyPath = $"{copyPath}/{f.Path}"
                })
                .FirstOrDefaultAsync(cancellationToken);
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
        Language? lang,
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
                    .Where(pf => pf.FileType != PersonFileType.ProfilePhoto)
                    .Select(f => f.FileMetadataId).ToList(),
                p.RegistrationAddressId,
                p.RegistrationAddress,
                p.ResidentialAddressId,
                p.ResidentialAddress,
                p.BirthplaceId,
                p.Birthplace,
                FallbackLanguage = p.RelationshipsTo
                    .Where(r => r.FromPersonId == personId)
                    .Select(r => r.Language)
                    .FirstOrDefault()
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

        var resolvedLanguage = lang ?? personData.FallbackLanguage;
        var langCode = LanguageHelper.ToCode(resolvedLanguage);

        var response = MapBaseResponse(
            personData.Person,
            personData.PersonTranslations,
            fileMetas,
            resolvedLanguage);

        response.RegistrationAddressResponse = MapAddress(personData.RegistrationAddress, personData.Person.RegistrationAddressId);
        response.ResidentialAddressResponse = MapAddress(personData.ResidentialAddress, personData.Person.ResidentialAddressId);
        response.BirthplaceResponse = MapAddress(personData.Birthplace, personData.Person.BirthplaceId);

        return response;
    }

    public async Task<CoOwnerResponse?> GetCoOwnerBySocialCardAsync(GetPersonBySocialCardQuery request, CancellationToken cancellationToken)
    {
        var person = await context.People
            .AsNoTracking()
            .Include(p => p.PersonTranslations)
            .Where(p => p.SocialCard == request.SocialCard)
            .FirstOrDefaultAsync(cancellationToken);

        if (person == null) return null;

        var langCode = LanguageHelper.ToCode(request.Language);
        var fullName = TranslationHelper.GetLocalizedValue(person.PersonTranslations, langCode, t => t.Firstname) + " " +
                          NameHelper.GetLastNameInitial(TranslationHelper.GetLocalizedValue(person.PersonTranslations, langCode, t => t.Lastname));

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
            Firstname = TranslationHelper.GetLocalizedValue(translations, langCode, t => t.Firstname),
            Lastname = TranslationHelper.GetLocalizedValue(translations, langCode, t => t.Lastname),
            Middlename = TranslationHelper.GetLocalizedValue(translations, langCode, t => t.Middlename),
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
                Firstname = t.Firstname,
                Lastname = t.Lastname,
                Middlename = t.Middlename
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
               .Where(pf => pf.FileType != PersonFileType.ProfilePhoto)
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
            .FirstOrDefaultAsync(u => u.PersonId == personId) ?? throw new NotFoundException(nameof(User), personId);

        var preferredLanguage = user.PreferredLanguage;

        var translations = person.PersonTranslations
             .Select(t => new PersonTranslationResponse
             {
                 Language = LanguageHelper.FromCode(t.Language),
                 Firstname = t.Firstname,
                 Middlename = t.Middlename,
                 Lastname = t.Lastname
             })
             .OrderBy(t => t.Language)
             .ToList();

        return new PersonTranslationsResponse
        {
            PreferredLanguage = preferredLanguage,
            Translations = translations
        };
    }

    public async Task<PersonBaseAccountInfoResponse?> GetPersonBaseAccountInfoAsync(string socialCard, CancellationToken cancellationToken)
    {
        var person = await context.People
            .AsNoTracking()
            .Include(p => p.PersonTranslations)
            .FirstOrDefaultAsync(p => p.SocialCard == socialCard, cancellationToken);

        if (person == null)
            return null;

        var userWithRoles = await context.Users
            .Where(u => u.PersonId == person.Id)
            .Select(u => new
            {
                User = u,
                Roles = (
                    from ur in context.AspNetUserRoles
                    join r in context.AspNetRoles on ur.RoleId equals r.Id
                    where ur.UserId == u.Id
                    select r.Name
                ).ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (userWithRoles != null && userWithRoles.Roles.Count > 1)
            throw new RestApiResponseException("USER_ALREADY_EMPLOYEE");

        var user = userWithRoles?.User;
        var preferredLang = user?.PreferredLanguage;

        var preferredLangCode = LanguageHelper.ToCode(preferredLang ?? Language.Hy);

        var firstTranslation = person.PersonTranslations.FirstOrDefault(t => t.Language == preferredLangCode);

        return new PersonBaseAccountInfoResponse
        {
            Firstname = firstTranslation?.Firstname,
            Lastname = firstTranslation?.Lastname,
            Middlename = firstTranslation?.Middlename,
            Birthdate = person.Birthdate,
            PreferredLanguage = preferredLang,
            IsLocalCitizen = person.IsLocalCitizen,
            SocialCard = person.SocialCard,
            CountryCode = user?.CountryCode,
            PhoneNumber = user?.PhoneNumber,
            Email = user?.Email,
            HasAccount = user != null,
            UserId = user?.Id
        };
    }

    public async Task<PaginatedList<PersonResponse>> GetPeopleByFilterAsync(
       GetPeopleByFilterQuery query,
       CancellationToken cancellationToken)
    {
        var langCode = query.Language.ToCode();

        var peopleQueryable =
            from person in context.People
            join user in context.Users on person.Id equals user.PersonId into personUsers
            from user in personUsers.DefaultIfEmpty()
            join userRole in context.AspNetUserRoles on user.Id equals userRole.UserId into userRoles
            from userRole in userRoles.DefaultIfEmpty()
            join role in context.AspNetRoles on userRole.RoleId equals role.Id into roles
            from role in roles.DefaultIfEmpty()
            where
                (query.IsDisabled
                    ? (user != null && user.DisableDate != null)
                    : (user == null || user.DisableDate == null))
                &&
                (role == null || role.Name != Roles.SuperAdmin)
                &&
                (
                    user == null ||
                    context.AspNetUserRoles.Count(r => r.UserId == user.Id) == 1
                    || (context.AspNetUserRoles.Count(r => r.UserId == user.Id) > 1 &&
                        person.VerificationStatus != VerificationStatus.None)
                )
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

        if (!string.IsNullOrWhiteSpace(query.Firstname))
        {
            var lower = query.Firstname.Trim().ToLower();
            peopleQueryable = peopleQueryable
                .Where(p => p.person.PersonTranslations
                    .Any(t => t.Firstname.Trim().ToLower().Contains(lower)));
        }

        if (!string.IsNullOrWhiteSpace(query.Lastname))
        {
            var lower = query.Lastname.Trim().ToLower();
            peopleQueryable = peopleQueryable
                .Where(p => p.person.PersonTranslations
                    .Any(t => t.Lastname.Trim().ToLower().Contains(lower)));
        }

        if (!string.IsNullOrWhiteSpace(query.Middlename))
        {
            var lower = query.Middlename.Trim().ToLower();
            peopleQueryable = peopleQueryable
                .Where(p => p.person.PersonTranslations
                    .Any(t => t.Middlename.Trim().ToLower().Contains(lower)));
        }

        if (query.IsUser.HasValue)
        {
            peopleQueryable = query.IsUser.Value ? peopleQueryable.Where(p => p.user != null) : peopleQueryable.Where(p => p.user == null);
        }

        var projectedQuery = peopleQueryable
            .Select(p => new
            {
                IsUser = p.user != null,
                UserId = p.user != null ? p.user.Id : string.Empty,
                PersonId = p.person.Id,
                PhoneNumber = p.user != null ? p.user.UserName : null,
                Email = p.user != null ? p.user.Email : null,
                p.person.SocialCard,
                p.person.IsPreverified,
                p.person.IdentityDocumentType,
                p.person.IdentityDocumentNumber,
                p.person.Birthdate,
                p.person.VerificationStatus,
                PersonTranslations = p.person.PersonTranslations.ToList(),
                RegistrationAddress = new
                {
                    RepublicName = p.person.RegistrationAddress!.Republic != null
                        ? p.person.RegistrationAddress.Republic.RepublicContents
                            .Where(rc => rc.Language == query.Language)
                            .Select(rc => rc.Name)
                            .FirstOrDefault()
                        : null,
                    ProvinceName = p.person.RegistrationAddress.Province != null
                        ? p.person.RegistrationAddress.Province.ProvinceContents
                            .Where(pc => pc.Language == query.Language)
                            .Select(pc => pc.Name)
                            .FirstOrDefault()
                        : null,
                    CommunityName = p.person.RegistrationAddress.Community != null
                        ? p.person.RegistrationAddress.Community.CommunityContents
                            .Where(cc => cc.Language == query.Language)
                            .Select(cc => cc.Name)
                            .FirstOrDefault()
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
            var firstName = TranslationHelper.GetLocalizedValue(p.PersonTranslations, langCode, t => t.Firstname);
            var lastName = TranslationHelper.GetLocalizedValue(p.PersonTranslations, langCode, t => t.Lastname);
            var middleName = TranslationHelper.GetLocalizedValue(p.PersonTranslations, langCode, t => t.Middlename);
            var fullName = $"{lastName} {firstName} {middleName}".Trim();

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
                    RepublicName = p.RegistrationAddress.RepublicName ?? "",
                    ProvinceName = p.RegistrationAddress.ProvinceName ?? "",
                    CommunityName = p.RegistrationAddress.CommunityName ?? "",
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
            var firstName = TranslationHelper.GetLocalizedValue(user.PersonTranslations, langCode, t => t.Firstname);
            var lastName = TranslationHelper.GetLocalizedValue(user.PersonTranslations, langCode, t => t.Lastname);
            var middleName = TranslationHelper.GetLocalizedValue(user.PersonTranslations, langCode, t => t.Middlename);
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
            join userRole in context.AspNetUserRoles on user.Id equals userRole.UserId
            join role in context.AspNetRoles on userRole.RoleId equals role.Id
            where user.DisableDate == null &&
                  role.Name != Roles.SuperAdmin &&
                  (
                      context.AspNetUserRoles.Count(r => r.UserId == user.Id) == 1
                      || (context.AspNetUserRoles.Count(r => r.UserId == user.Id) > 1 &&
                          user.Person.VerificationStatus != VerificationStatus.None)
                  )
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
}

