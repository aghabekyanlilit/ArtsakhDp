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
                Files = p.PersonFiles.Select(f => new FileMetadataResponse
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
                PersonFileIds = p.PersonFiles.Select(f => f.FileMetadataId).ToList(),
                p.RegistrationAddressId,
                p.ResidentialAddressId,
                BirthplaceAddressId = p.BirthplaceId,
                FallbackLanguage = p.RelationshipsTo
                    .Where(r => r.FromPersonId == currentUserService.PersonId)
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
            PersonFiles = files.Select(f => new FileMetadataResponse
            {
                Id = f.Id,
                Filename = f.Filename,
                Path = f.Path,
                FileSize = f.FileSize,
                Extenstion = f.Extenstion,
                CopyPath = $"{copyPath}/{f.Path}"
            }).ToList()
        };
    }

    public async Task<PersonProfileResponse> GetPersonProfileAsync(CancellationToken cancellationToken)
    {
        var personId = currentUserService.PersonId
            ?? throw new NotFoundException(nameof(Person), "PersonId is null");

        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();

        return await context.People
            .AsNoTracking()
            .Where(p => p.Id == personId)
            .Select(p => new PersonProfileResponse
            {
                IdentityDocumentType = p.IdentityDocumentType,
                IdentityDocumentNumber = p.IdentityDocumentNumber,
                DocumentIssueDate = p.DocumentIssueDate,
                DocumentExpiryDate = p.DocumentExpiryDate,
                DocumentIssuer = p.DocumentIssuer,
                Gender = p.Gender,
                AddressMatches = p.AddressMatches,
                RegistrationAddressResponse = p.RegistrationAddress == null ? null : new AddressResponse
                {
                    Id = p.RegistrationAddress.Id,
                    RepublicId = p.RegistrationAddress.RepublicId,
                    ProvinceId = p.RegistrationAddress.ProvinceId,
                    CommunityId = p.RegistrationAddress.CommunityId,
                    StreetAndNumber = p.RegistrationAddress.StreetAndNumber
                },
                ResidentialAddressResponse = p.ResidentialAddress == null ? null : new AddressResponse
                {
                    Id = p.ResidentialAddress.Id,
                    RepublicId = p.ResidentialAddress.RepublicId,
                    ProvinceId = p.ResidentialAddress.ProvinceId,
                    CommunityId = p.ResidentialAddress.CommunityId,
                    StreetAndNumber = p.ResidentialAddress.StreetAndNumber
                },
                BirthplaceResponse = p.Birthplace == null ? null : new AddressResponse
                {
                    Id = p.Birthplace.Id,
                    RepublicId = p.Birthplace.RepublicId,
                    ProvinceId = p.Birthplace.ProvinceId,
                    CommunityId = p.Birthplace.CommunityId,
                    StreetAndNumber = p.Birthplace.StreetAndNumber
                },
                Education = p.Education,
                Degree = p.Degree,
                Profession = p.Profession,
                Occupation = p.Occupation,
                StudyInstitution = p.StudyInstitution,
                HealthCondition = p.HealthCondition,
                DependentsCount = p.DependentsCount,
                IsWillingToReturnToHomeland = p.IsWillingToReturnToHomeland,
                ReturnToHomelandComment = p.ReturnToHomelandComment,
                NeedsFinancialAssistance = p.NeedsFinancialAssistance,
                FinancialAssistanceNeedComment = p.FinancialAssistanceNeedComment,
                IsWillingToProvideFinancialAssistance = p.IsWillingToProvideFinancialAssistance,
                FinancialAssistanceOfferComment = p.FinancialAssistanceOfferComment,
                HasPropertyInArtsakh = p.HasPropertyInArtsakh,
                PersonFiles = p.PersonFiles
                    .Select(f => new FileMetadataResponse
                    {
                        Id = f.FileMetadata.Id,
                        Filename = f.FileMetadata.Filename,
                        Path = f.FileMetadata.Path,
                        FileSize = f.FileMetadata.FileSize,
                        Extenstion = f.FileMetadata.Extenstion,
                        CopyPath = $"{copyPath}/{f.FileMetadata.Path}"
                    }).ToList()
            })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException(nameof(Person), personId);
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
                 Language = Enum.TryParse<Language>(t.Language, true, out var lang) ? lang : Language.Hy,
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

        var user = await context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.PersonId == person.Id, cancellationToken);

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
            SocialCard = person.SocialCard,
            CountryCode = user?.CountryCode,
            PhoneNumber = user?.PhoneNumber,
            Email = user?.Email,
            HasAccount = user != null
        };
    }
}

