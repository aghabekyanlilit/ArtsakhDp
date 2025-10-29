using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Exports;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Application.FileMetadataEntries.Models.Responses;
using ArtsakhApp.Application.People.Models.Queries;
using ArtsakhApp.Application.People.Models.Responses;
using ArtsakhApp.Application.People.Models.Responses.Base;
using ArtsakhApp.Application.PersonRelationships.Models.Queries;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;
using OfficeOpenXml;

namespace ArtsakhApp.Application.People;
public partial class PersonService
{
    public async Task<Result<PersonSearchMinimalResponse?>> GetBySocialCardAsync(
        GetPersonByIdentityQuery request,
        CancellationToken cancellationToken)
    {
        var person = await context.People
            .AsNoTracking()
            .Include(p => p.PersonTranslations)
            .FirstOrDefaultAsync(p => p.SocialCard == request.SocialCard, cancellationToken);

        var currentPersonId = currentUserService.PersonId;
        var currentPerson = await context.People
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == currentPersonId, cancellationToken);

        if (currentPerson != null && currentPerson.SocialCard == request.SocialCard)
            return AppErrors.PersonErrors.DataMismatch;

        if (person == null)
        {
            if (UniqueSocialNumberGenerator.IsSystemGeneratedSSN(request.SocialCard))
            {
                return AppErrors.PersonErrors.InvalidSSN;
            }

            return Result<PersonSearchMinimalResponse?>.Success(null);
        }

        var alreadyFamilyMember = await context.PersonRelationships
            .AsNoTracking()
            .AnyAsync(r => r.FromPersonId == currentPersonId && r.ToPersonId == person.Id, cancellationToken);

        if (alreadyFamilyMember)
            return AppErrors.PersonRelationshipErrors.AlreadyAttached;

        if (DateTime.TryParse(request.Birthdate, out var birthdate))
        {
            if (person.Birthdate.Date != birthdate.Date)
                return AppErrors.PersonErrors.DataMismatch;
        }

        var langCode = LanguageHelper.ToCode(request.Language);

        var firstName = TranslationHelper.GetLocalizedValue(person.PersonTranslations, langCode, t => t.FirstName);
        var lastName = TranslationHelper.GetLocalizedValue(person.PersonTranslations, langCode, t => t.LastName);
        var middleName = TranslationHelper.GetLocalizedValue(person.PersonTranslations, langCode, t => t.MiddleName);

        return Result<PersonSearchMinimalResponse?>.Success(
            new PersonSearchMinimalResponse
            {
                Id = person.Id,
                FullName = MaskFullName(firstName, lastName, middleName),
                Birthdate = person.Birthdate
            });
    }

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

        if (currentUserService.IsCustomer())
        {
            var isSelf = personId == currentUserService.PersonId;

            if (!isSelf)
            {
                var relationship = await context.PersonRelationships
                .AsNoTracking()
                .Where(p => p.FromPersonId == fromPersonId && p.ToPersonId == personId)
                .Select(p => new { p.RelationshipType })
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new NotFoundException(nameof(PersonRelationship));

                relationshipType = relationship.RelationshipType;
            }
        }

        else if (fromPersonId != null)
        {
            var relationship = await context.PersonRelationships
               .AsNoTracking()
               .Where(p => p.FromPersonId == fromPersonId && p.ToPersonId == personId)
               .Select(p => new { p.RelationshipType })
               .FirstOrDefaultAsync(cancellationToken)
               ?? throw new NotFoundException(nameof(PersonRelationship));

            relationshipType = relationship.RelationshipType;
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
        response.RegistrationAddressResponse = AddressMappings.MapProjectedAddress(registrationAddress!, langCode);
        response.ResidentialAddressResponse = AddressMappings.MapProjectedAddress(residentialAddress!, langCode);
        response.BirthplaceResponse = AddressMappings.MapProjectedAddress(birthplaceAddress!, langCode);
        response.RelationshipType = relationshipType;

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
               .FirstOrDefaultAsync(u => u.PersonId == id, cancellationToken);

            query.Language = user?.PreferredLanguage;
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

        response.RegistrationAddressResponse = MapAddress(personData.RegistrationAddress, personData.Person.RegistrationAddressId);
        response.ResidentialAddressResponse = MapAddress(personData.ResidentialAddress, personData.Person.ResidentialAddressId);
        response.BirthplaceResponse = MapAddress(personData.Birthplace, personData.Person.BirthplaceId);

        return response;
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
            SocialCard = person.IsLocalCitizen ? person.SocialCard : null,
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
        var peopleQueryable = BuildPeopleFilterQuery(query);

        var projectedQuery = peopleQueryable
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
                Translations = p.PersonTranslations,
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

            else if (p.User == null)
            {
                languageToUse = p.Translations.OrderBy(t => t.Created).FirstOrDefault()?.Language;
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
        var customersQueryable = GetUsersForNotification(query);

        var projectedQuery = customersQueryable
         .Select(u => new
         {
             u.Id,
             UserName = u.User != null ? u.User.UserName : string.Empty,
             Email = u.User != null ? u.User.Email : string.Empty,
             u.SocialCard,
             u.Birthdate,
             u.VerificationStatus,
             PersonTranslations = u.PersonTranslations.ToList(),
             RegistrationAddress = new
             {
                 RepublicName = u.RegistrationAddress!.Republic != null
                    ? u.RegistrationAddress.Republic.RepublicContents
                        .Where(rc => rc.Language == query.Language)
                        .Select(rc => rc.Name)
                        .FirstOrDefault()
                    : null,
                 ProvinceName = u.RegistrationAddress.Province != null
                    ? u.RegistrationAddress.Province.ProvinceContents
                        .Where(pc => pc.Language == query.Language)
                        .Select(pc => pc.Name)
                        .FirstOrDefault()
                    : null,
                 CommunityName = u.RegistrationAddress.Community != null
                    ? u.RegistrationAddress.Community.CommunityContents
                        .Where(cc => cc.Language == query.Language)
                        .Select(cc => cc.Name)
                        .FirstOrDefault()
                    : null,
                 StreetAndNumber = u.RegistrationAddress != null ? u.RegistrationAddress.StreetAndNumber : null
             },
             ResidentialAddress = new
             {
                 RepublicName = u.ResidentialAddress!.Republic != null
                    ? u.ResidentialAddress.Republic.RepublicContents
                        .Where(rc => rc.Language == query.Language)
                        .Select(rc => rc.Name)
                        .FirstOrDefault()
                    : null,
                 ProvinceName = u.ResidentialAddress.Province != null
                    ? u.ResidentialAddress.Province.ProvinceContents
                        .Where(pc => pc.Language == query.Language)
                        .Select(pc => pc.Name)
                        .FirstOrDefault()
                    : null,
                 CommunityName = u.ResidentialAddress.Community != null
                    ? u.ResidentialAddress.Community.CommunityContents
                        .Where(cc => cc.Language == query.Language)
                        .Select(cc => cc.Name)
                        .FirstOrDefault()
                    : null,
                 StreetAndNumber = u.ResidentialAddress != null ? u.ResidentialAddress.StreetAndNumber : null
             },
             Birthplace = new
             {
                 RepublicName = u.Birthplace!.Republic != null
                    ? u.Birthplace.Republic.RepublicContents
                        .Where(rc => rc.Language == query.Language)
                        .Select(rc => rc.Name)
                        .FirstOrDefault()
                    : null,
                 ProvinceName = u.Birthplace.Province != null
                    ? u.Birthplace.Province.ProvinceContents
                        .Where(pc => pc.Language == query.Language)
                        .Select(pc => pc.Name)
                        .FirstOrDefault()
                    : null,
                 CommunityName = u.Birthplace.Community != null
                    ? u.Birthplace.Community.CommunityContents
                        .Where(cc => cc.Language == query.Language)
                        .Select(cc => cc.Name)
                        .FirstOrDefault()
                    : null,
                 StreetAndNumber = u.Birthplace != null ? u.Birthplace.StreetAndNumber : null
             },
             u.Created
         });

        var users = await projectedQuery
            .OrderByDescending(u => u.Created)
            .PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);

        var customers = users.Items.Select(user =>
        {
            var firstName = TranslationHelper.GetLocalizedValue(user.PersonTranslations, langCode, t => t.FirstName);
            var lastName = TranslationHelper.GetLocalizedValue(user.PersonTranslations, langCode, t => t.LastName);
            var middleName = TranslationHelper.GetLocalizedValue(user.PersonTranslations, langCode, t => t.MiddleName);
            var fullName = $"{lastName} {firstName} {middleName}".Trim();

            return new PersonForNotificationResponse
            {
                PersonId = user.Id,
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

    public IQueryable<Person> GetUsersForNotification(GetPeopleForNotificationQuery query)
    {
        var customersQueryable = context.People
            .AsNoTracking()
            .Where(p => p.User != null && p.User.DisableDate == null)
            .AsQueryable();

        if (query.Status.HasValue)
            customersQueryable = customersQueryable.Where(u => u.VerificationStatus == query.Status.Value);

        if (DateTime.TryParse(query.BirthdateStart, out var startDate))
            customersQueryable = customersQueryable.Where(u => u.Birthdate >= startDate.Date);

        if (DateTime.TryParse(query.BirthdateEnd, out var endDate))
            customersQueryable = customersQueryable.Where(u => u.Birthdate <= endDate.Date);

        if (query.Gender.HasValue)
            customersQueryable = customersQueryable.Where(u => u.Gender == query.Gender);

        if (query.RegistrationAddressRepublicId.HasValue)
            customersQueryable = customersQueryable.Where(u => u.RegistrationAddress.RepublicId == query.RegistrationAddressRepublicId);

        if (query.RegistrationAddressProvinceId.HasValue)
            customersQueryable = customersQueryable.Where(u => u.RegistrationAddress.ProvinceId == query.RegistrationAddressProvinceId);

        if (query.RegistrationAddressCommunityId.HasValue)
            customersQueryable = customersQueryable.Where(u => u.RegistrationAddress.CommunityId == query.RegistrationAddressCommunityId);

        if (query.ResidentialAddressRepublicId.HasValue)
            customersQueryable = customersQueryable.Where(u => u.ResidentialAddress.RepublicId == query.ResidentialAddressRepublicId);

        if (query.ResidentialAddressProvinceId.HasValue)
            customersQueryable = customersQueryable.Where(u => u.ResidentialAddress.ProvinceId == query.ResidentialAddressProvinceId);

        if (query.ResidentialAddressCommunityId.HasValue)
            customersQueryable = customersQueryable.Where(u => u.ResidentialAddress.CommunityId == query.ResidentialAddressCommunityId);

        if (query.BirthplaceRepublicId.HasValue)
            customersQueryable = customersQueryable.Where(u => u.Birthplace.RepublicId == query.BirthplaceRepublicId);

        if (query.BirthplaceProvinceId.HasValue)
            customersQueryable = customersQueryable.Where(u => u.Birthplace.ProvinceId == query.BirthplaceProvinceId);

        if (query.BirthplaceCommunityId.HasValue)
            customersQueryable = customersQueryable.Where(u => u.Birthplace.CommunityId == query.BirthplaceCommunityId);

        return customersQueryable;
    }

    public async Task<PaginatedList<NonLocalCitizenResponse>> GetNonLocalCitizensAsync(
         GetNonLocalCitizensQuery query,
         CancellationToken cancellationToken)
    {
        var langCode = query.Language.ToCode();

        var peopleQueryable = context.People
            .AsNoTracking()
            .Where(p => p.IsLocalCitizen == false)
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

        var projectedQuery = peopleQueryable
            .Select(p => new
            {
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
                PersonTranslations = p.PersonTranslations.ToList(),
                p.RelationshipsFrom,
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
                CreatedAt = p.Created
            });

        var people = await projectedQuery
            .OrderByDescending(p => p.CreatedAt)
            .PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);

        var nonLocalCitizens = people.Items.Select(p =>
        {
            var firstName = TranslationHelper.GetLocalizedValue(p.PersonTranslations, langCode, t => t.FirstName);
            var lastName = TranslationHelper.GetLocalizedValue(p.PersonTranslations, langCode, t => t.LastName);
            var middleName = TranslationHelper.GetLocalizedValue(p.PersonTranslations, langCode, t => t.MiddleName);
            var fullName = $"{lastName} {firstName} {middleName}".Trim();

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
                    RepublicName = p.RegistrationAddress.RepublicName ?? "",
                    ProvinceName = p.RegistrationAddress.ProvinceName ?? "",
                    CommunityName = p.RegistrationAddress.CommunityName ?? "",
                    StreetAndNumber = p.RegistrationAddress.StreetAndNumber
                },
                Status = p.VerificationStatus,
                PersonType = personType
            };
        }).ToList();

        return new PaginatedList<NonLocalCitizenResponse>(
            nonLocalCitizens,
            people.TotalCount,
            query.PageNumber,
            query.PageSize
        );
    }

    public async Task<MemoryStream?> ExportPeopleByFilterAsync(GetPeopleByFilterQuery query, CancellationToken cancellationToken)
    {
        var langCode = (query.Language ?? Language.Hy).ToCode();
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
        var headers = ExportHeadersProvider.GetHeaders(ExportType.People, query.Language ?? Language.Hy);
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

            worksheet.Cells[Y, 7].Value = item.Email;
            worksheet.Cells[Y, 8].Value = item.IsPreverified;
            worksheet.Cells[Y, 9].Value = item.IsUser;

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

    private IQueryable<Person> BuildPeopleFilterQuery(GetPeopleByFilterQuery query)
    {
        var peopleQueryable = context.People
            .AsNoTracking()
            .Where(p => (query.IsDisabled
                            ? (p.User != null && p.User.DisableDate != null)
                            : (p.User == null || p.User.DisableDate == null))
                        && !(p.User == null && !p.RelationshipsTo.Any() && p.AssetCoOwnerships.Any())
                        && p.MergedToPersonId == null)
            .AsQueryable();

        if (query.Status.HasValue)
            peopleQueryable = peopleQueryable.Where(p => p.VerificationStatus == query.Status.Value);

        if (!string.IsNullOrWhiteSpace(query.PhoneNumber))
            peopleQueryable = peopleQueryable.Where(p => p.User != null && p.User.UserName!.Contains(query.PhoneNumber));

        if (!string.IsNullOrWhiteSpace(query.Email))
            peopleQueryable = peopleQueryable.Where(p => p.User != null && p.User.Email!.Contains(query.Email));

        if (!string.IsNullOrWhiteSpace(query.SocialCard))
            peopleQueryable = peopleQueryable.Where(p => p.SocialCard.Contains(query.SocialCard));

        if (query.IdentityDocumentType.HasValue)
            peopleQueryable = peopleQueryable.Where(p => p.IdentityDocumentType == query.IdentityDocumentType);

        if (!string.IsNullOrWhiteSpace(query.IdentityDocumentNumber))
            peopleQueryable = peopleQueryable.Where(p => p.IdentityDocumentNumber!.Contains(query.IdentityDocumentNumber));

        if (DateTime.TryParse(query.BirthdateStart, out var startDate))
            peopleQueryable = peopleQueryable.Where(p => p.Birthdate >= startDate.Date);

        if (DateTime.TryParse(query.BirthdateEnd, out var endDate))
            peopleQueryable = peopleQueryable.Where(p => p.Birthdate <= endDate.Date);

        if (query.RepublicId.HasValue)
            peopleQueryable = peopleQueryable.Where(p => p.RegistrationAddress.RepublicId == query.RepublicId);

        if (query.ProvinceId.HasValue)
            peopleQueryable = peopleQueryable.Where(p => p.RegistrationAddress.ProvinceId == query.ProvinceId);

        if (query.CommunityId.HasValue)
            peopleQueryable = peopleQueryable.Where(p => p.RegistrationAddress.CommunityId == query.CommunityId);

        if (!string.IsNullOrWhiteSpace(query.StreetAndNumber))
            peopleQueryable = peopleQueryable.Where(p => p.RegistrationAddress.StreetAndNumber.Contains(query.StreetAndNumber));

        if (!string.IsNullOrWhiteSpace(query.FirstName))
        {
            var lower = query.FirstName.Trim().ToLower();
            peopleQueryable = peopleQueryable.Where(p => p.PersonTranslations.Any(t => t.FirstName.Trim().ToLower().Contains(lower)));
        }

        if (!string.IsNullOrWhiteSpace(query.LastName))
        {
            var lower = query.LastName.Trim().ToLower();
            peopleQueryable = peopleQueryable.Where(p => p.PersonTranslations.Any(t => t.LastName.Trim().ToLower().Contains(lower)));
        }

        if (!string.IsNullOrWhiteSpace(query.MiddleName))
        {
            var lower = query.MiddleName.Trim().ToLower();
            peopleQueryable = peopleQueryable.Where(p => p.PersonTranslations.Any(t => t.MiddleName.Trim().ToLower().Contains(lower)));
        }

        if (query.IsUser.HasValue)
            peopleQueryable = query.IsUser.Value
                ? peopleQueryable.Where(p => p.User != null)
                : peopleQueryable.Where(p => p.User == null);

        if (query.Language.HasValue)
        {
            if (query.ShowBaseOnly == true)
                peopleQueryable = peopleQueryable.Where(p => p.User != null && p.User.PreferredLanguage == query.Language);
            else
                peopleQueryable = peopleQueryable.Where(p => p.PersonTranslations.Any(t => t.Language == LanguageHelper.ToCode((Language)query.Language)));
        }

        return peopleQueryable;
    }

    public async Task<PaginatedList<OrphanedPersonResponse>> GetOrphanedPeopleAsync(
        GetOrphanedPeopleQuery query, 
        CancellationToken cancellationToken)
    {
        var langCode = query.Language.ToCode();

        var peopleQueryable = context.People
            .AsNoTracking()
            .Where(p => p.User == null 
                && !p.RelationshipsTo.Any()
                && !p.RelationshipsFrom.Any()
                && !p.AssetCoOwnerships.Any())
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.SocialCard))
            peopleQueryable = peopleQueryable
                .Where(p => p.SocialCard.Contains(query.SocialCard));

        if (DateTime.TryParse(query.BirthdateStart, out var startDate))
            peopleQueryable = peopleQueryable
                .Where(p => p.Birthdate >= startDate.Date);

        if (DateTime.TryParse(query.BirthdateEnd, out var endDate))
            peopleQueryable = peopleQueryable
                .Where(p => p.Birthdate <= endDate.Date);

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
                PersonId = p.Id,
                p.SocialCard,
                p.Birthdate,
                p.VerificationStatus,
                PersonTranslations = p.PersonTranslations.ToList(),
                CreatedAt = p.Created
            });

        var people = await projectedQuery
            .OrderByDescending(p => p.CreatedAt)
            .PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);

        var orphanedPeople = people.Items.Select(p =>
        {
            var firstName = TranslationHelper.GetLocalizedValue(p.PersonTranslations, langCode, t => t.FirstName);
            var lastName = TranslationHelper.GetLocalizedValue(p.PersonTranslations, langCode, t => t.LastName);
            var middleName = TranslationHelper.GetLocalizedValue(p.PersonTranslations, langCode, t => t.MiddleName);
            var fullName = $"{lastName} {firstName} {middleName}".Trim();

            return new OrphanedPersonResponse
            {
                PersonId = p.PersonId,
                FullName = fullName,
                SocialCard = p.SocialCard,
                Birthdate = p.Birthdate,
                VerificationStatus = p.VerificationStatus,
            };
        }).ToList();

        return new PaginatedList<OrphanedPersonResponse>(
            orphanedPeople,
            people.TotalCount,
            query.PageNumber,
            query.PageSize
        );
    }
}

