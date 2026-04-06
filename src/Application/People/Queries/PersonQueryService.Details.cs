using System;
using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Helpers.Translation;
using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Application.FileMetadataEntries.Models.Responses;
using ArtsakhApp.Application.People.Models.Queries;
using ArtsakhApp.Application.People.Models.Responses;
using ArtsakhApp.Application.People.Models.Responses.Base;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People.Queries;
public partial class PersonQueryService
{
    public async Task<PersonDetailResponse> GetPersonDetailByIdAsync(
        Guid? fromPersonId,
        Guid? personId,
        Language? lang,
        CancellationToken cancellationToken)
    {
        fromPersonId ??= currentUserService.PersonId;
        personId ??= currentUserService.PersonId;

        if (personId == null)
            throw new NotFoundException(nameof(Person));

        RelationshipType? relationshipType = null;
        Language? relationshipLanguage = null;
        var isSelf = personId == currentUserService.PersonId;

        if (currentUserService.IsCustomer())
        {
            if (!isSelf)
            {
                var relationship = await context.PersonRelationships
                    .AsNoTracking()
                    .Where(p => p.FromPersonId == fromPersonId && p.ToPersonId == personId)
                    .Select(p => new { p.RelationshipType, p.Language })
                    .FirstOrDefaultAsync(cancellationToken)
                    ?? throw new NotFoundException(nameof(PersonRelationship));

                relationshipType = relationship.RelationshipType;
                relationshipLanguage = relationship.Language;
            }
        }
        else if (fromPersonId != null)
        {
            var relationship = await context.PersonRelationships
               .AsNoTracking()
               .Where(p => p.FromPersonId == fromPersonId && p.ToPersonId == personId)
               .Select(p => new { p.RelationshipType, p.Language })
               .FirstOrDefaultAsync(cancellationToken)
               ?? throw new NotFoundException(nameof(PersonRelationship));

            relationshipType = relationship.RelationshipType;
            relationshipLanguage = relationship.Language;
        }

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
                PreferredLanguage = p.User != null
                    ? (Language?)p.User.PreferredLanguage
                    : null,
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
               u.ProfilePhoto,
               u.UserName,
               u.Email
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

        var resolvedLanguage = isSelf
            ? personData.PreferredLanguage
            : (currentUserService.IsCustomer() ? relationshipLanguage : lang)
              ?? personData.FallbackLanguage;

        var langCode = LanguageHelper.ToCode(resolvedLanguage!.Value);

        var response = MapBaseResponse(
            personData.Person,
            personData.PersonTranslations,
            fileMetas,
            resolvedLanguage!.Value);

        response.SocialCard = personData.Person.SocialCard;

        response.ProfilePhoto = profilePhoto;
        response.RegistrationAddressResponse = AddressMappings.MapProjectedAddress(registrationAddress!, langCode);
        response.ResidentialAddressResponse = AddressMappings.MapProjectedAddress(residentialAddress!, langCode);
        response.BirthplaceResponse = AddressMappings.MapProjectedAddress(birthplaceAddress!, langCode);
        response.RelationshipType = relationshipType;

        if (currentUserService.IsEmployee())
        {
            response.Phone = user?.UserName;
            response.Email = user?.Email;
        }

        return response;
    }

    public async Task<PersonDetailBaseResponse> GetPersonFormDataByIdAsync(
        GetPersonDetailBaseByIdQuery query,
        CancellationToken cancellationToken)
    {
        var id = query.PersonId ?? currentUserService.PersonId
            ?? throw new ArgumentNullException(nameof(query.PersonId), "PersonId cannot be null.");

        if (!currentUserService.IsEmployee() && query.PersonId == null && id != currentUserService.PersonId)
            throw new UnauthorizedAccessException("Access denied.");

        if (currentUserService.IsEmployee())
        {
            await permissionCheckerService.EnsureHasPermissionAsync(
                InformationType.Person,
                ActionType.Edit,
                cancellationToken);
        }

        if (query.PersonId == null && query.Language == null)
        {
            var user = await context.Users
               .AsNoTracking()
               .Select(u => new
               {
                   u.PersonId,
                   u.PreferredLanguage,
                   u.PhoneNumber,
                   u.Email
               })
               .FirstOrDefaultAsync(u => u.PersonId == id, cancellationToken);

            query.Language = user?.PreferredLanguage;
        }
        else if (currentUserService.IsEmployee())
        {
            // user will be fetched again later if needed or already fetched in the block above
        }

        var personData = await context.People
            .AsNoTracking()
            .Where(p => p.Id == id)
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
            ?? throw new NotFoundException(nameof(Person), id);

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

        var langCode = LanguageHelper.ToCode(query.Language ?? Language.Hy);

        var response = MapBaseResponse(
            personData.Person,
            personData.PersonTranslations,
            fileMetas,
            query.Language ?? Language.Hy);

        response.SocialCard = response.IsLocalCitizen == true ? personData.Person.SocialCard : null;
        response.RegistrationAddressResponse = MapAddress(personData.RegistrationAddress, personData.Person.RegistrationAddressId);
        response.ResidentialAddressResponse = MapAddress(personData.ResidentialAddress, personData.Person.ResidentialAddressId);
        response.BirthplaceResponse = MapAddress(personData.Birthplace, personData.Person.BirthplaceId);

        if (currentUserService.IsEmployee())
        {
            var user = await context.Users
                .AsNoTracking()
                .Where(u => u.PersonId == id)
                .Select(u => new { u.PhoneNumber, u.Email })
                .FirstOrDefaultAsync(cancellationToken);

            response.Phone = user?.PhoneNumber;
            response.Email = user?.Email;
        }

        return response;
    }

    public async Task<PersonStep2DataResponse> GetPersonStep2DataByIdAsync(
        GetPersonDetailBaseByIdQuery query,
        CancellationToken cancellationToken)
    {
        var id = query.PersonId ?? currentUserService.PersonId
            ?? throw new ArgumentNullException(nameof(query.PersonId), "PersonId cannot be null.");

        if (!currentUserService.IsEmployee() && query.PersonId != null && id != currentUserService.PersonId)
            throw new UnauthorizedAccessException("Access denied.");

        if (currentUserService.IsEmployee())
        {
            await permissionCheckerService.EnsureHasPermissionAsync(
                InformationType.Person,
                ActionType.Edit,
                cancellationToken);
        }

        var personData = await context.People
            .AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new
            {
                Person = p,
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
            ?? throw new NotFoundException(nameof(Person), id);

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

        var response = MapStep2Response(
            personData.Person,
            fileMetas);

        response.RegistrationAddressResponse = MapAddress(personData.RegistrationAddress, personData.Person.RegistrationAddressId);
        response.ResidentialAddressResponse = MapAddress(personData.ResidentialAddress, personData.Person.ResidentialAddressId);
        response.BirthplaceResponse = MapAddress(personData.Birthplace, personData.Person.BirthplaceId);

        return response;
    }

    private PersonStep2DataResponse MapStep2Response(
        Person person,
        List<FileMetadataResponse> files)
    {
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();

        return new PersonStep2DataResponse
        {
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
            VerificationStatus = person.VerificationStatus,
            FatherTribeName = person.FatherTribeName,
            MotherTribeName = person.MotherTribeName,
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

    private PersonDetailResponse MapBaseResponse(
        Person person,
        ICollection<PersonTranslation> translations,
        List<FileMetadataResponse> files,
        Language language)
    {
        var langCode = LanguageHelper.ToCode(language);
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();

        var translation = TranslationHelper.GetLocalizedTranslation(translations, langCode);

        return new PersonDetailResponse
        {
            Language = language,
            FirstName = translation?.FirstName ?? string.Empty,
            LastName = translation?.LastName ?? string.Empty,
            MiddleName = translation?.MiddleName ?? string.Empty,
            IsLocalCitizen = person.IsLocalCitizen,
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
            FatherTribeName = person.FatherTribeName,
            MotherTribeName = person.MotherTribeName,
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

    public async Task<PersonNamePhotoResponse> GetPersonNameAndPhotoAsync(
        GetPersonNameAndPhotoQuery query,
        CancellationToken cancellationToken)
    {
        var langCode = LanguageHelper.ToCode(query.Language);

        var userData = await context.Users
            .AsNoTracking()
            .Where(u => u.PersonId == query.PersonId)
            .Select(u => new
            {
                u.ProfilePhoto,
                u.EmployeeProfile,
                u.UserName,
                u.Person.PersonTranslations
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (userData == null)
            throw new NotFoundException(nameof(User), query.PersonId);

        string fullName = userData.EmployeeProfile != null
            ? $"{userData.EmployeeProfile.FirstName} {userData.EmployeeProfile.LastName}"
            : userData.PersonTranslations?
                .Where(t => t.Language == langCode)
                .Select(t => $"{t.FirstName} {t.LastName}")
                .FirstOrDefault()
              ?? userData.PersonTranslations?
                .Select(t => $"{t.FirstName} {t.LastName}")
                .FirstOrDefault()
              ?? userData.UserName
              ?? "Unknown";

        FileMetadataResponse? profilePhoto = null;
        if (userData.ProfilePhoto != null)
        {
            var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();
            profilePhoto = new FileMetadataResponse
            {
                Id = userData.ProfilePhoto.Id,
                Filename = userData.ProfilePhoto.Filename,
                Path = userData.ProfilePhoto.Path,
                FileSize = userData.ProfilePhoto.FileSize,
                Extenstion = userData.ProfilePhoto.Extenstion,
                CopyPath = $"{copyPath}/{userData.ProfilePhoto.Path}"
            };
        }

        return new PersonNamePhotoResponse
        {
            FullName = fullName,
            ProfilePhoto = profilePhoto
        };
    }
}
