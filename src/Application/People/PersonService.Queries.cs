using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Application.FileMetadataEntries.Models.Responses;
using ArtsakhApp.Application.People.Models.Queries;
using ArtsakhApp.Application.People.Models.Responses;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People;
public partial class PersonService
{
    public async Task<PersonDetailResponse?> GetBySocialCardAsync(GetPersonBySocialCardQuery request, CancellationToken cancellationToken)
    {
        var personData = await context.People
            .AsNoTracking()
            .Where(p => p.SocialCard == request.SocialCard)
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
            throw new NotFoundException(nameof(Person), request.SocialCard);

        var response = MapBaseResponse(
            personData.Person,
            personData.Translations,
            personData.Files,
            request.Language
        );

        response.RegistrationAddressResponse = MapAddress(personData.RegistrationAddress, personData.Person.RegistrationAddressId);
        response.ResidentialAddressResponse = MapAddress(personData.ResidentialAddress, personData.Person.ResidentialAddressId);
        response.BirthplaceResponse = MapAddress(personData.Birthplace, personData.Person.BirthplaceId);

        return response;
    }

    public async Task<PersonDetailResponse> GetPersonDetailByIdAsync(
       Guid? personId,
       Language? lang,
       CancellationToken cancellationToken)
    {
        personId ??= currentUserService.PersonId;

        if (personId == null)
            throw new NotFoundException(nameof(Person), "PersonId is null");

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

    public async Task<PersonNameResponse?> GetNameBySocialCardAsync(GetPersonBySocialCardQuery request, CancellationToken cancellationToken)
    {
        var person = await context.People
            .AsNoTracking()
            .Include(p => p.PersonTranslations)
            .Where(p => p.SocialCard == request.SocialCard)
            .FirstOrDefaultAsync(cancellationToken);

        if (person == null) return null;

        var langCode = LanguageHelper.ToCode(request.Language);
        var firstname = TranslationHelper.GetLocalizedValue(person.PersonTranslations, langCode, t => t.Firstname);
        var lastname = TranslationHelper.GetLocalizedValue(person.PersonTranslations, langCode, t => t.Lastname);

        return new PersonNameResponse
        {
            Firstname = firstname,
            Lastname = lastname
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
}

