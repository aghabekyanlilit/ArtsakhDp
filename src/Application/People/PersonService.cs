using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.Addresses;
using ArtsakhApp.Application.Addresses.Models;
using ArtsakhApp.Application.Addresses.Responses;
using ArtsakhApp.Application.Common.Exceptions;
using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.FileMetadataEntries;
using ArtsakhApp.Application.FileMetadataEntries.Models;
using ArtsakhApp.Application.FileMetadataEntries.Responses;
using ArtsakhApp.Application.People.Models;
using ArtsakhApp.Application.People.Responses;
using ArtsakhApp.Application.PersonFiles;
using ArtsakhApp.Application.PersonFiles.Models;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People;
public class PersonService(
    IApplicationDbContext context, 
    IAddressService addressService,
    IPersonFileService personFileService,
    IFileMetadataService fileMetadataService,
    ICurrentUserService currentUserService,
    IFileMetadataUrlHelper fileMetadataUrlHelper) : IPersonService
{
    private Guid CurrentUserId => Guid.Parse(currentUserService.Id ?? throw new NotFoundException(nameof(User)));

    public async Task<Guid> StartPersonProfileAsync(PersonBasicRequest request, CancellationToken cancellationToken)
    {
        var lang = LanguageHelper.ToCode(request.Language);

        if (!string.IsNullOrWhiteSpace(request.SocialCard))
        {
            var existingPerson = await context.People
               .AsNoTracking()
               .FirstOrDefaultAsync(p => p.SocialCard == request.SocialCard, cancellationToken);

            if (existingPerson != null)
            {
                existingPerson.Firstname[lang] = request.Firstname;
                existingPerson.Lastname[lang] = request.Lastname;
                existingPerson.Middlename[lang] = request.Middlename;
                existingPerson.Birthdate = Convert.ToDateTime(request.Birthdate);

                context.People.Update(existingPerson);

                return existingPerson.Id;
            }
        }

        string socialCard = request.IsLocalCitizen
            ? request.SocialCard
            : await GenerateUniqueSocialCardAsync(cancellationToken);

        bool isPreverified = false;
        if (request.IsLocalCitizen)
        {
            isPreverified = await context.PreverifiedSocialCards
                .AsNoTracking()
                .AnyAsync(p => p.SocialCard == socialCard, cancellationToken);
        }

        var person = new Person
        {
            Id = Guid.NewGuid(),
            Firstname = new Dictionary<string, string> { [lang] = request.Firstname },
            Lastname = new Dictionary<string, string> { [lang] = request.Lastname },
            Middlename = new Dictionary<string, string> { [lang] = request.Middlename },
            SocialCard = socialCard,
            Birthdate = Convert.ToDateTime(request.Birthdate),
            IsPreverified = isPreverified,
        };

        await context.People.AddAsync(person, cancellationToken);

        return person.Id;
    }
    public async Task CompletePersonProfileAsync(PersonExtendedRequest request, List<CreateFileMetadataRequest> createFileMetadataRequests, CancellationToken cancellationToken)
    {
        var uploadedFileIds = new List<Guid>();
        bool hasFiles = createFileMetadataRequests?.Count > 0;

        try
        {
            if (hasFiles)
            {
                uploadedFileIds = await fileMetadataService.CreateFileMetadataEntriesAsync(createFileMetadataRequests!, cancellationToken);
            }

            await context.BeginTransactionAsync();

            var person = await context.People.FindAsync(request.PersonId, cancellationToken)
                            ?? throw new NotFoundException(nameof(Person), request.PersonId);

            person.IdentityDocumentType = request.IdentityDocumentType;
            person.IdentityDocumentNumber = request.IdentityDocumentNumber;
            person.DocumentIssueDate = Convert.ToDateTime(request.DocumentIssueDate);
            person.DocumentExpiryDate = Convert.ToDateTime(request.DocumentExpiryDate);
            person.DocumentIssuer = request.DocumentIssuer;
            person.Gender = request.Gender;
            person.Education = request.Education;
            person.Degree = request.Degree;
            person.Profession = request.Profession;
            person.Occupation = request.Occupation;
            person.StudyInstitution = request.StudyInstitution;
            person.HealthCondition = request.HealthCondition;
            person.DependentsCount = request.DependentsCount;
            person.IsWillingToReturnToHomeland = request.IsWillingToReturnToHomeland;
            person.ReturnToHomelandComment = request.ReturnToHomelandComment;
            person.NeedsFinancialAssistance = request.NeedsFinancialAssistance;
            person.FinancialAssistanceNeedComment = request.FinancialAssistanceNeedComment;
            person.IsWillingToProvideFinancialAssistance = request.IsWillingToProvideFinancialAssistance;
            person.FinancialAssistanceOfferComment = request.FinancialAssistanceOfferComment;
            person.HasPropertyInArtsakh = request.HasPropertyInArtsakh;

            if (request.RegistrationAddress != null)
            {
                var (id, brief) = await addressService.UpsertAddressAsync(request.RegistrationAddress, true, cancellationToken);
                person.RegistrationAddressId = id;
                person.RegistrationBrief = brief;
            }

            if (request.ResidentialAddress != null)
            {
                var (id, brief) = await addressService.UpsertAddressAsync(request.ResidentialAddress, true, cancellationToken);
                person.ResidentialAddressId = id;
                person.RegistrationBrief = brief;
            }

            if (request.Birthplace != null)
            {
                var (id, brief) = await addressService.UpsertAddressAsync(request.Birthplace, true, cancellationToken);
                person.BirthplaceId = id;
                person.BirthplaceBrief = brief;
            }

            await personFileService.CreatePersonFilesAsync(new CreatePersonFilesRequest
            {
                PersonId = person.Id,
                FileMetadataIds = uploadedFileIds,
                FileType = DeterminePersonFileType(request.IdentityDocumentType)
            }, cancellationToken);

            await context.CommitTransactionAsync();
        }
        catch (Exception ex)
        {
            if (uploadedFileIds.Count > 0)
            {
                var deletionTasks = uploadedFileIds.Select(fileId => fileMetadataService.DeleteFileMetadataAsync(fileId, cancellationToken));
                await Task.WhenAll(deletionTasks);
            }

            throw new RestApiResponseException($"Error while creating person: {ex.Message}");
        }
    }
    public async Task<Guid> CreatePersonAsync(FullPersonRequest request, List<CreateFileMetadataRequest> createFileMetadataRequests, CancellationToken cancellationToken)
    {
        var uploadedFileIds = new List<Guid>();
        bool hasFiles = createFileMetadataRequests?.Count > 0;

        try
        {
            if (hasFiles)
            {
                uploadedFileIds = await fileMetadataService.CreateFileMetadataEntriesAsync(createFileMetadataRequests!, cancellationToken);
            }

            await context.BeginTransactionAsync();
            var lang = LanguageHelper.ToCode(request.Language);

            string socialCard = request.IsLocalCitizen
                ? request.SocialCard
                : await GenerateUniqueSocialCardAsync(cancellationToken);

            bool isPreverified = false;
            if (request.IsLocalCitizen)
            {
                isPreverified = await context.PreverifiedSocialCards
                    .AsNoTracking()
                    .AnyAsync(p => p.SocialCard == socialCard, cancellationToken);
            }

            var person = new Person
            {
                Firstname = new Dictionary<string, string> { [lang] = request.Firstname },
                Lastname = new Dictionary<string, string> { [lang] = request.Lastname },
                Middlename = new Dictionary<string, string> { [lang] = request.Middlename },
                SocialCard = socialCard,
                IsPreverified = isPreverified,
                Birthdate = Convert.ToDateTime(request.Birthdate),
                IdentityDocumentType = request.IdentityDocumentType,
                IdentityDocumentNumber = request.IdentityDocumentNumber,
                DocumentIssueDate = Convert.ToDateTime(request.DocumentIssueDate),
                DocumentExpiryDate = Convert.ToDateTime(request.DocumentExpiryDate),
                DocumentIssuer = request.DocumentIssuer,
                Gender = request.Gender,
                Education = request.Education,
                Degree = request.Degree,
                Profession = request.Profession,
                Occupation = request.Occupation,
                StudyInstitution = request.StudyInstitution,
                HealthCondition = request.HealthCondition,
                DependentsCount = request.DependentsCount,
                IsWillingToReturnToHomeland = request.IsWillingToReturnToHomeland,
                ReturnToHomelandComment = request.ReturnToHomelandComment,
                NeedsFinancialAssistance = request.NeedsFinancialAssistance,
                FinancialAssistanceNeedComment = request.FinancialAssistanceNeedComment,
                IsWillingToProvideFinancialAssistance = request.IsWillingToProvideFinancialAssistance,
                FinancialAssistanceOfferComment = request.FinancialAssistanceOfferComment,
                HasPropertyInArtsakh = request.HasPropertyInArtsakh
            };

            if (request.RegistrationAddress != null)
            {
                var (id, brief) = await addressService.UpsertAddressAsync(request.RegistrationAddress, true, cancellationToken);
                person.RegistrationAddressId = id;
                person.RegistrationBrief = brief;
            }

            if (request.ResidentialAddress != null)
            {
                var (id, brief) = await addressService.UpsertAddressAsync(request.ResidentialAddress, true, cancellationToken);
                person.ResidentialAddressId = id;
                person.RegistrationBrief = brief;
            }

            if (request.Birthplace != null)
            {
                var (id, brief) = await addressService.UpsertAddressAsync(request.Birthplace, true, cancellationToken);
                person.BirthplaceId = id;
                person.BirthplaceBrief = brief;
            }

            await context.People.AddAsync(person, cancellationToken);

            await context.BeginTransactionAsync();
            await context.SaveChangesAsync(cancellationToken);

            await personFileService.CreatePersonFilesAsync(new CreatePersonFilesRequest
            {
                PersonId = person.Id,
                FileMetadataIds = uploadedFileIds
            }, cancellationToken);

            await context.CommitTransactionAsync();

            return person.Id;
        }
        catch (Exception ex)
        {
            if (uploadedFileIds.Count > 0)
            {
                var deletionTasks = uploadedFileIds.Select(fileId => fileMetadataService.DeleteFileMetadataAsync(fileId, cancellationToken));
                await Task.WhenAll(deletionTasks);
            }

            throw new RestApiResponseException($"Error while creating person: {ex.Message}");
        }
    }

    public async Task UpdateBasicInfoAsync(Guid personId, PersonBasicRequest request, CancellationToken cancellationToken)
    {
        var person = await context.People
            .FirstOrDefaultAsync(p => p.Id == personId, cancellationToken);

        if (person == null)
        {
            throw new RestApiResponseException("Person not found");
        }

        var lang = LanguageHelper.ToCode(request.Language);

        person.Firstname[lang] = request.Firstname;
        person.Lastname[lang] = request.Lastname;
        person.Middlename[lang] = request.Middlename;
        person.Birthdate = Convert.ToDateTime(request.Birthdate);

        context.People.Update(person);
    }

    public async Task UpdatePersonAsync(UpdatePersonRequest request, CancellationToken cancellationToken)
    {
        var uploadedFileIds = new List<Guid>();
        bool hasFiles = request.CreateFileMetadataRequests?.Count > 0;

        try
        {
            if (hasFiles)
            {
                uploadedFileIds = await fileMetadataService.CreateFileMetadataEntriesAsync(request.CreateFileMetadataRequests!, cancellationToken);
            }

            await context.BeginTransactionAsync();

            var person = await context.People
                .Include(p => p.RegistrationAddress)
                .Include(p => p.ResidentialAddress)
                .Include(p => p.Birthplace)
                .FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken);

            if (person == null)
                throw new NotFoundException(nameof(Person), request.Id);

            var personRequest = request.FullPersonRequest;
            var lang = LanguageHelper.ToCode(personRequest.Language);
           
            person.Firstname[lang] = personRequest.Firstname;
            person.Lastname[lang] = personRequest.Lastname;
            person.Middlename[lang] = personRequest.Middlename;
            person.SocialCard = personRequest.SocialCard;
            person.Birthdate = Convert.ToDateTime(personRequest.Birthdate);
            person.IdentityDocumentType = personRequest.IdentityDocumentType;
            person.IdentityDocumentNumber = personRequest.IdentityDocumentNumber;
            person.DocumentIssueDate = Convert.ToDateTime(personRequest.DocumentIssueDate);
            person.DocumentExpiryDate = Convert.ToDateTime(personRequest.DocumentExpiryDate);
            person.DocumentIssuer = personRequest.DocumentIssuer;
            person.Gender = personRequest.Gender;
            person.Education = personRequest.Education;
            person.Degree = personRequest.Degree;
            person.Profession = personRequest.Profession;
            person.Occupation = personRequest.Occupation;
            person.StudyInstitution = personRequest.StudyInstitution;
            person.HealthCondition = personRequest.HealthCondition;
            person.DependentsCount = personRequest.DependentsCount;
            person.IsWillingToReturnToHomeland = personRequest.IsWillingToReturnToHomeland;
            person.ReturnToHomelandComment = personRequest.ReturnToHomelandComment;
            person.NeedsFinancialAssistance = personRequest.NeedsFinancialAssistance;
            person.FinancialAssistanceNeedComment = personRequest.FinancialAssistanceNeedComment;
            person.IsWillingToProvideFinancialAssistance = personRequest.IsWillingToProvideFinancialAssistance;
            person.FinancialAssistanceOfferComment = personRequest.FinancialAssistanceOfferComment;
            person.HasPropertyInArtsakh = personRequest.HasPropertyInArtsakh;
            person.AddressNotMatch = personRequest.AddressNotMatch;

            (Guid? regId, AddressBrief? regBrief) = await UpsertOrDeleteAddressAsync(
                personRequest.RegistrationAddress,
                person.RegistrationAddressId,
                () => addressService.UpsertAddressAsync(personRequest.RegistrationAddress!, true, cancellationToken),
                id => addressService.DeleteAddressAsync(id, cancellationToken));

            person.RegistrationAddressId = regId;
            person.RegistrationBrief = regBrief;

            (Guid? resId, AddressBrief? resBrief) = await UpsertOrDeleteAddressAsync(
                personRequest.ResidentialAddress,
                person.ResidentialAddressId,
                () => addressService.UpsertAddressAsync(personRequest.ResidentialAddress!, true, cancellationToken),
                id => addressService.DeleteAddressAsync(id, cancellationToken));

            person.ResidentialAddressId = resId;
            person.ResidentialBrief = resBrief;

            (Guid? birthId, AddressBrief? birthBrief) = await UpsertOrDeleteAddressAsync(
                personRequest.Birthplace,
                person.BirthplaceId,
                () => addressService.UpsertAddressAsync(personRequest.Birthplace!, true, cancellationToken),
                id => addressService.DeleteAddressAsync(id, cancellationToken));

            person.BirthplaceId = birthId;
            person.BirthplaceBrief = birthBrief;

            await context.SaveChangesAsync(cancellationToken);

            if (request.DeletedFileMetadataIds?.Count > 0)
            {
                var deleteRequest = new DeletePersonFilesRequest
                {
                    PersonId = person.Id,
                    FileMetadataIds = request.DeletedFileMetadataIds
                };
                await personFileService.DeletePersonFilesAsync(deleteRequest, cancellationToken);
            }

            if (hasFiles)
            {
                await personFileService.CreatePersonFilesAsync(new CreatePersonFilesRequest
                {
                    PersonId = person.Id,
                    FileMetadataIds = uploadedFileIds
                }, cancellationToken);
            }

            await context.CommitTransactionAsync();
        }
        catch (Exception ex)
        {
            if (uploadedFileIds.Count > 0)
            {
                var deletionTasks = uploadedFileIds.Select(fileId => fileMetadataService.DeleteFileMetadataAsync(fileId, cancellationToken));
                await Task.WhenAll(deletionTasks);
            }

            throw new RestApiResponseException($"Error while updating person: {ex.Message}");
        }
    }

    public async Task<PersonDetailResponse?> GetBySocialCardAsync(GetPersonBySocialCardRequest request, CancellationToken cancellationToken)
    {
        var person = await context.People
            .AsNoTracking()
            .Include(x => x.RegistrationAddress)
            .Include(p => p.ResidentialAddress)
            .Include(p => p.Birthplace)
            .Include(p => p.PersonFiles)
                .ThenInclude(pf => pf.FileMetadata)
            .FirstOrDefaultAsync(p => p.SocialCard == request.SocialCard, cancellationToken) 
            ?? throw new NotFoundException(nameof(Person), request.SocialCard);

        var response = MapBaseResponse(person, request.Language);

        response.RegistrationAddressResponse = MapAddress(person.RegistrationAddress, person.RegistrationAddressId);
        response.ResidentialAddressResponse = MapAddress(person.ResidentialAddress, person.ResidentialAddressId);
        response.BirthplaceResponse = MapAddress(person.Birthplace, person.BirthplaceId);

        return response;
    }

    public async Task UpdateLanguageNamesAsync(UpdatePersonNameRequest request, CancellationToken cancellationToken)
    {
        var person = await context.People.FindAsync(request.PersonId, cancellationToken)
                        ?? throw new NotFoundException(nameof(Person), request.PersonId);
      
        var lang = LanguageHelper.ToCode(request.Language);

        if (!string.IsNullOrWhiteSpace(request.Firstname))
        {
            person.Firstname ??= new Dictionary<string, string>();
            if (!person.Firstname.ContainsKey(lang))
                person.Firstname[lang] = request.Firstname;
        }

        if (!string.IsNullOrWhiteSpace(request.Lastname))
        {
            person.Lastname ??= new Dictionary<string, string>();
            if (!person.Lastname.ContainsKey(lang))
                person.Lastname[lang] = request.Lastname;
        }

        if (!string.IsNullOrWhiteSpace(request.Middlename))
        {
            person.Middlename ??= new Dictionary<string, string>();
            if (!person.Middlename.ContainsKey(lang))
                person.Middlename[lang] = request.Middlename;
        }

        context.People.Update(person);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<PersonDetailResponse> GetPersonDetailByIdAsync(Guid personId, CancellationToken cancellationToken)
    {
        var person = await context.People
            .AsNoTracking()
            .Include(p => p.PersonFiles)
                .ThenInclude(pf => pf.FileMetadata)
            .FirstOrDefaultAsync(p => p.Id == personId, cancellationToken) 
            ?? throw new NotFoundException(nameof(Person), personId);
            
        var language = await context.PersonRelationships
            .AsNoTracking()
            .Where(r => r.ToPersonId == personId && r.FromPersonId == CurrentUserId)
            .Select(r => r.Language)
            .FirstOrDefaultAsync(cancellationToken);

        var response = MapBaseResponse(person, language);

        response.RegistrationBrief = person.RegistrationBrief;
        response.ResidentialBrief = person.ResidentialBrief;
        response.BirthplaceBrief = person.BirthplaceBrief;

        return response;
    }

    private PersonDetailResponse MapBaseResponse(Person person, Language language)
    {
        var langCode = LanguageHelper.ToCode(language);
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();

        return new PersonDetailResponse
        {
            Firstname = TranslationHelper.GetLocalizedValue(person.Firstname, langCode),
            Lastname = TranslationHelper.GetLocalizedValue(person.Lastname, langCode),
            Middlename = TranslationHelper.GetLocalizedValue(person.Middlename, langCode),
            SocialCard = person.SocialCard,
            Birthdate = person.Birthdate,
            IdentityDocumentType = person.IdentityDocumentType,
            IdentityDocumentNumber = person.IdentityDocumentNumber,
            DocumentIssueDate = person.DocumentIssueDate,
            DocumentExpiryDate = person.DocumentExpiryDate,
            DocumentIssuer = person.DocumentIssuer,
            Gender = person.Gender,
            AddressNotMatch = person.AddressNotMatch,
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
            PersonFiles = person.PersonFiles.Select(f => new FileMetadataResponse
            {
                Id = f.FileMetadata.Id,
                Filename = f.FileMetadata.Filename,
                Path = f.FileMetadata.Path,
                FileSize = f.FileMetadata.FileSize,
                Extenstion = f.FileMetadata.Extenstion,
                CopyPath = $"{copyPath}/{f.FileMetadata.Path}"
            }).ToList()
        };
    }

    public async Task<PersonNameResponse?> GetNameBySocialCardAsync(GetPersonBySocialCardRequest request, CancellationToken cancellationToken)
    {
        var person = await context.People
            .AsNoTracking()
            .Where(p => p.SocialCard == request.SocialCard)
            .Select(p => new { p.Firstname, p.Lastname })
            .FirstOrDefaultAsync(cancellationToken);

        if (person == null) return null;

        var langCode = LanguageHelper.ToCode(request.Language);
        var firstname = TranslationHelper.GetLocalizedValue(person.Firstname, langCode);
        var lastname = TranslationHelper.GetLocalizedValue(person.Lastname, langCode);

        return new PersonNameResponse
        {
            Firstname = firstname,
            Lastname = lastname
        };
    }

    private static PersonFileType DeterminePersonFileType(IdentityDocumentType identityDocumentType)
    {
        return identityDocumentType switch
        {
            IdentityDocumentType.Passport => PersonFileType.Passport,
            IdentityDocumentType.BirthCertificate => PersonFileType.BirthCertificate,
            _ => throw new ArgumentException("Invalid IdentityDocumentType.")
        };
    }

    private static AddressResponse? MapAddress(Address? address, Guid? addressId)
    {
        if (address == null)
            return null;

        return new AddressResponse
        {
            Id = addressId ?? Guid.Empty,
            RepublicId = address.RepublicId,
            ProvinceId = address.ProvinceId,
            CommunityId = address.CommunityId,
            StreetAndNumber = address.StreetAndNumber
        };
    }

    private async Task<string> GenerateUniqueSocialCardAsync(CancellationToken cancellationToken)
    {
        const int maxAttempts = 5;
        int attempts = 0;
        string socialCard;

        do
        {
            if (attempts++ >= maxAttempts)
            {
                throw new InvalidOperationException("Failed to generate a unique SocialCard after multiple attempts.");
            }

            socialCard = UniqueSocialNumberGenerator.Generate();

        } while (await context.People.AnyAsync(p => p.SocialCard == socialCard, cancellationToken));

        return socialCard;
    }

    private async Task<(Guid? AddressId, AddressBrief? Brief)> UpsertOrDeleteAddressAsync(
        UpsertAddressRequest? newAddress,
        Guid? currentAddressId,
        Func<Task<(Guid Id, AddressBrief? Brief)>> upsertFunc,
        Func<Guid, Task> deleteFunc)
    {
        if (newAddress != null)
        {
            var (id, brief) = await upsertFunc();
            return (id, brief);
        }
        else if (currentAddressId.HasValue)
        {
            await deleteFunc(currentAddressId.Value);
        }

        return (null, null);
    }
}
