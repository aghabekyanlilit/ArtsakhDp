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

    public async Task<PersonDetailResponse> GetPersonDetailByIdAsync(Guid personId, Language? lang, CancellationToken cancellationToken)
    {
        var personData = await context.People
            .AsNoTracking()
            .Where(p => p.Id == personId)
            .Select(p => new
            {
                Person = p,
                p.PersonTranslations,
                PersonFiles = p.PersonFiles.Select(f => new FileMetadataResponse
                {
                    Id = f.FileMetadata.Id,
                    Filename = f.FileMetadata.Filename,
                    Path = f.FileMetadata.Path,
                    FileSize = f.FileMetadata.FileSize,
                    Extenstion = f.FileMetadata.Extenstion
                }).ToList(),
                RegistrationAddress = p.ResidentialAddress == null ? null : new
                {
                    p.RegistrationAddress.Id,
                    p.RegistrationAddress.StreetAndNumber,
                    Republic = p.RegistrationAddress.Republic == null ? null : new
                    {
                        p.RegistrationAddress.Republic.Id,
                        Contents = p.RegistrationAddress.Republic.RepublicContents
                            .Select(c => new
                            {
                                c.Name,
                                c.Language
                            }).ToList()
                    },
                    Province = p.RegistrationAddress.Province == null ? null : new
                    {
                        p.RegistrationAddress.Province.Id,
                        Contents = p.RegistrationAddress.Province.ProvinceContents
                            .Select(c => new
                            {
                                c.Name,
                                c.Language
                            }).ToList()
                    },
                    Community = p.RegistrationAddress.Community == null ? null : new
                    {
                        p.RegistrationAddress.Community.Id,
                        Contents = p.RegistrationAddress.Community.CommunityContents
                            .Select(c => new
                            {
                                c.Name,
                               c.Language
                            }).ToList()
                    }
                },
                ResidentialAddress = p.ResidentialAddress == null ? null : new
                {
                    p.ResidentialAddress.Id,
                    p.ResidentialAddress.StreetAndNumber,
                    Republic = p.ResidentialAddress.Republic == null ? null : new
                    {
                        p.ResidentialAddress.Republic.Id,
                        Contents = p.ResidentialAddress.Republic.RepublicContents
                            .Select(c => new
                            {
                                c.Name,
                                c.Language
                            }).ToList()
                    },
                    Province = p.ResidentialAddress.Province == null ? null : new
                    {
                        p.ResidentialAddress.Province.Id,
                        Contents = p.ResidentialAddress.Province.ProvinceContents
                            .Select(c => new
                            {
                                c.Name,
                                c.Language
                            }).ToList()
                    },
                    Community = p.ResidentialAddress.Community == null ? null : new
                    {
                        p.ResidentialAddress.Community.Id,
                        Contents = p.ResidentialAddress.Community.CommunityContents
                            .Select(c => new
                            {
                                c.Name,
                                c.Language
                            }).ToList()
                    }
                },

                BirthplaceAddress = p.Birthplace == null ? null : new
                {
                    p.Birthplace.Id,
                    p.Birthplace.StreetAndNumber,
                    Republic = p.Birthplace.Republic == null ? null : new
                    {
                        p.Birthplace.Republic.Id,
                        Contents = p.Birthplace.Republic.RepublicContents
                            .Select(c => new
                            {
                                c.Name,
                                c.Language
                            }).ToList()
                    },
                    Province = p.Birthplace.Province == null ? null : new
                    {
                        p.Birthplace.Province.Id,
                        Contents = p.Birthplace.Province.ProvinceContents
                            .Select(c => new
                            {
                                c.Name,
                                c.Language
                            }).ToList()
                    },
                    Community = p.Birthplace.Community == null ? null : new
                    {
                        p.Birthplace.Community.Id,
                        Contents = p.Birthplace.Community.CommunityContents
                            .Select(c => new
                            {
                                c.Name,
                                c.Language
                            }).ToList()
                    }
                },
                FallbackLanguage = p.RelationshipsTo
                    .Where(r => r.FromPersonId == currentUserService.PersonId)
                    .Select(r => r.Language)
                    .FirstOrDefault()
            })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException(nameof(Person), personId);

        var resolvedLanguage = lang ?? personData.FallbackLanguage;

        var response = MapBaseResponse(
            personData.Person,
            personData.PersonTranslations,
            personData.PersonFiles,
            resolvedLanguage
        );

        var langCode = LanguageHelper.ToCode(resolvedLanguage);
        response.RegistrationAddressResponse = AddressMappingHelper.MapProjectedAddress(personData.RegistrationAddress!, langCode);
        response.ResidentialAddressResponse = AddressMappingHelper.MapProjectedAddress(personData.ResidentialAddress!, langCode);
        response.BirthplaceResponse = AddressMappingHelper.MapProjectedAddress(personData.BirthplaceAddress!, langCode);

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
}
