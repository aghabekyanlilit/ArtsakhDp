using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.Addresses;
using ArtsakhApp.Application.Common.Exceptions;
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
    IFileMetadataUrlHelper fileMetadataUrlHelper) : IPersonService
{
    public async Task<Guid> StartPersonProfileAsync(string userId, PersonBasicRequest request, CancellationToken cancellationToken)
    {
        var lang = LanguageHelper.ToCode(request.Language);

        var socialCard = request.IsLocalCitizen
           ? request.SocialCard
           : UniqueSocialNumberGenerator.Generate();

        var person = new Person
        {
            Firstname = new Dictionary<string, string> { [lang] = request.Firstname },
            Lastname = new Dictionary<string, string> { [lang] = request.Lastname },
            Middlename = new Dictionary<string, string> { [lang] = request.Middlename },
            SocialCard = socialCard,
            Birthdate = request.Birthdate,
            UserId = userId,
        };

        await context.People.AddAsync(person, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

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

            var person = await context.People.FindAsync(request.PersonId, cancellationToken);
            if (person == null)
                throw new NotFoundException("Person not found");

            person.IdentityDocumentType = request.IdentityDocumentType;
            person.IdentityDocumentNumber = request.IdentityDocumentNumber;
            person.DocumentIssueDate = request.DocumentIssueDate;
            person.DocumentExpiryDate = request.DocumentExpiryDate;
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
                var (id, brief) = await addressService.CreateAddressAsync(request.RegistrationAddress, true, cancellationToken);
                person.RegistrationAddressId = id;
                person.RegistrationBrief = brief;
            }

            if (request.ResidentialAddress != null)
            {
                var (id, brief) = await addressService.CreateAddressAsync(request.ResidentialAddress, true, cancellationToken);
                person.ResidentialAddressId = id;
                person.RegistrationBrief = brief;
            }

            if (request.Birthplace != null)
            {
                var (id, brief) = await addressService.CreateAddressAsync(request.Birthplace, true, cancellationToken);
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

            throw new RestApiResponseException($"Error while creating building: {ex.Message}");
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

            var socialCard = request.IsLocalCitizen
              ? request.SocialCard
              : UniqueSocialNumberGenerator.Generate();

            var person = new Person
            {
                Firstname = new Dictionary<string, string> { [lang] = request.Firstname },
                Lastname = new Dictionary<string, string> { [lang] = request.Lastname },
                Middlename = new Dictionary<string, string> { [lang] = request.Middlename },
                SocialCard = socialCard,
                Birthdate = request.Birthdate,
                IdentityDocumentType = request.IdentityDocumentType,
                IdentityDocumentNumber = request.IdentityDocumentNumber,
                DocumentIssueDate = request.DocumentIssueDate,
                DocumentExpiryDate = request.DocumentExpiryDate,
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
                var (id, brief) = await addressService.CreateAddressAsync(request.RegistrationAddress, true, cancellationToken);
                person.RegistrationAddressId = id;
                person.RegistrationBrief = brief;
            }

            if (request.ResidentialAddress != null)
            {
                var (id, brief) = await addressService.CreateAddressAsync(request.ResidentialAddress, true, cancellationToken);
                person.ResidentialAddressId = id;
                person.RegistrationBrief = brief;
            }

            if (request.Birthplace != null)
            {
                var (id, brief) = await addressService.CreateAddressAsync(request.Birthplace, true, cancellationToken);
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

            throw new RestApiResponseException($"Error while creating building: {ex.Message}");
        }
    }

    public async Task UpdatePersonAsync(Guid personId, FullPersonRequest request, List<Guid> deletedFileMetadataIds,
       List<CreateFileMetadataRequest> createFileMetadataRequests, CancellationToken cancellationToken)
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

            var person = await context.People
                .Include(p => p.RegistrationAddress)
                .Include(p => p.ResidentialAddress)
                .Include(p => p.Birthplace)
                .FirstOrDefaultAsync(p => p.Id == personId, cancellationToken);

            if (person == null)
                throw new InvalidOperationException("Person not found.");

            var lang = LanguageHelper.ToCode(request.Language);

            person.Firstname[lang] = request.Firstname;
            person.Lastname[lang] = request.Lastname;
            person.Middlename[lang] = request.Middlename;
            person.SocialCard = request.SocialCard;
            person.Birthdate = request.Birthdate;
            person.IdentityDocumentType = request.IdentityDocumentType;
            person.IdentityDocumentNumber = request.IdentityDocumentNumber;
            person.DocumentIssueDate = request.DocumentIssueDate;
            person.DocumentExpiryDate = request.DocumentExpiryDate;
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
            person.AddressNotMatch = request.AddressNotMatch;

            if (request.RegistrationAddress != null)
            {
                var (id, brief) = await addressService.CreateAddressAsync(request.RegistrationAddress, true, cancellationToken);
                person.RegistrationAddressId = id;
                person.RegistrationBrief = brief;
            }
            else
            {
                person.RegistrationAddressId = null;
                person.RegistrationBrief = null;
            }

            if (request.ResidentialAddress != null)
            {
                var (id, brief) = await addressService.CreateAddressAsync(request.ResidentialAddress, true, cancellationToken);
                person.ResidentialAddressId = id;
                person.ResidentialBrief = brief;
            }
            else
            {
                person.ResidentialAddressId = null;
                person.ResidentialBrief = null;
            }

            if (request.Birthplace != null)
            {
                var (id, brief) = await addressService.CreateAddressAsync(request.Birthplace, true, cancellationToken);
                person.BirthplaceId = id;
                person.BirthplaceBrief = brief;
            }
            else
            {
                person.BirthplaceId = null;
                person.BirthplaceBrief = null;
            }

            await context.SaveChangesAsync(cancellationToken);

            if (deletedFileMetadataIds?.Count > 0)
            {
                var deleteRequest = new DeletePersonFilesRequest
                {
                    PersonId = person.Id,
                    FileMetadataIds = deletedFileMetadataIds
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

    public async Task<PersonResponse?> GetBySocialCardAsync(string socialCard, CancellationToken cancellationToken)
    {
        var person = await context.People
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.SocialCard == socialCard, cancellationToken);

        return person == null ? null : MapToResponse(person, Language.Hy);
    }

    public async Task<PersonResponse?> GetByIdentifierNumberAsync(string identifierNumber, CancellationToken cancellationToken)
    {
        var person = await context.People
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.IdentityDocumentNumber == identifierNumber, cancellationToken);

        return person == null ? null : MapToResponse(person, Language.Hy);
    }

    public async Task UpdateLanguageNamesAsync(UpdatePersonNameRequest request, CancellationToken cancellationToken)
    {
        var person = await context.People.FindAsync(request.PersonId, cancellationToken);
        if (person == null) return;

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
            .FirstOrDefaultAsync(p => p.Id == personId, cancellationToken);

        if (person == null)
            throw new NotFoundException(nameof(Person), personId);

        var langCode = LanguageHelper.ToCode(Language.Hy);
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();

        return new PersonDetailResponse
        {
            Firstname = person.Firstname[langCode],
            Lastname = person.Lastname[langCode],
            Middlename = person.Middlename[langCode],
            SocialCard = person.SocialCard,
            Birthdate = person.Birthdate,
            IdentityDocumentType = person.IdentityDocumentType,
            IdentityDocumentNumber = person.IdentityDocumentNumber,
            DocumentIssueDate = person.DocumentIssueDate,
            DocumentExpiryDate = person.DocumentExpiryDate,
            DocumentIssuer = person.DocumentIssuer,
            Gender = person.Gender,
            AddressNotMatch = person.AddressNotMatch,
            RegistrationBrief = person.RegistrationBrief,
            ResidentialBrief = person.ResidentialBrief,
            BirthplaceBrief = person.BirthplaceBrief,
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
                Filename = f.FileMetadata.Filename,
                Path = f.FileMetadata.Path,
                FileSize = f.FileMetadata.FileSize,
                Extenstion = f.FileMetadata.Extenstion,
                CopyPath = $"{copyPath}/{f.FileMetadata.Path}"
            }).ToList()
        };
    }
    private static PersonResponse MapToResponse(Person person, Language language)
    {
        var langCode = LanguageHelper.ToCode(language);

        return new PersonResponse
        {
            Id = person.Id,
            Firstname = person.Firstname.TryGetValue(langCode, out var fname) ? fname : string.Empty,
            Lastname = person.Lastname.TryGetValue(langCode, out var lname) ? lname : string.Empty,
            Middlename = person.Middlename.TryGetValue(langCode, out var mname) ? mname : string.Empty,
            SocialCard = person.SocialCard,
            IdentityDocumentNumber = person.IdentityDocumentNumber,
            Birthdate = person.Birthdate,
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
}
