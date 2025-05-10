using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.Addresses;
using ArtsakhApp.Application.Common.Exceptions;
using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Application.FileBases;
using ArtsakhApp.Application.FileBases.Models;
using ArtsakhApp.Application.People.Models;
using ArtsakhApp.Application.People.Responses;
using ArtsakhApp.Application.PersonFileBases;
using ArtsakhApp.Application.PersonFileBases.Models;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People;
public class PersonService(
    IApplicationDbContext context, 
    IAddressService addressService,
    IPersonFileBaseService personFileBaseService,
    IFileMetadataService fileMetadataService) : IPersonService
{
    public async Task<Guid> StartPersonProfileAsync(PersonBasicRequest request, CancellationToken cancellationToken)
    {
        var lang = LanguageHelper.ToCode(request.Language);

        var person = new Person
        {
            Firstname = new Dictionary<string, string> { [lang] = request.Firstname },
            Lastname = new Dictionary<string, string> { [lang] = request.Lastname },
            Middlename = new Dictionary<string, string> { [lang] = request.Middlename },
            SocialCard = request.SocialCard,
            Birthdate = request.Birthdate,
            PhoneNumber = request.PhoneNumber,
            Email = request.Email
        };

        await context.People.AddAsync(person, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        return person.Id;
    }
    public async Task CompletePersonProfileAsync(PersonExtendedRequest request, List<CreateFileMetadataRequest> createFileBaseRequests, CancellationToken cancellationToken)
    {
        var uploadedFileIds = new List<Guid>();
        bool hasFiles = createFileBaseRequests?.Count > 0;

        FileType fileType = DetermineFileType(request.IdentityDocumentType);

        try
        {
            if (hasFiles)
            {
                uploadedFileIds = await fileMetadataService.CreateFileBasesAsync(createFileBaseRequests!, fileType, cancellationToken);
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
                var registrationAddress = await addressService.CreateAddressAsync(request.RegistrationAddress, cancellationToken);
                person.RegistrationAddressId = registrationAddress.Item1;
                person.RegistrationBrief = registrationAddress.Item2;
            }

            if (request.ResidentialAddress != null)
            {
                var residentialAddress = await addressService.CreateAddressAsync(request.ResidentialAddress, cancellationToken);
                person.ResidentialAddressId = residentialAddress.Item1;
                person.RegistrationBrief = residentialAddress.Item2;
            }

            if (request.Birthplace != null)
            {
                var birthplace = await addressService.CreateAddressAsync(request.Birthplace, cancellationToken);
                person.BirthplaceId = birthplace.Item1;
                person.BirthplaceBrief = birthplace.Item2;
            }

            await personFileBaseService.CreatePersonFileBasesAsync(new CreatePersonFileBasesRequest
            {
                PersonId = person.Id,
                FileBaseIds = uploadedFileIds
            }, cancellationToken);

            await context.CommitTransactionAsync();
        }
        catch (Exception ex)
        {
            if (uploadedFileIds.Count > 0)
            {
                var deletionTasks = uploadedFileIds.Select(fileId => fileMetadataService.DeleteFileBaseAsync(fileId, cancellationToken));
                await Task.WhenAll(deletionTasks);
            }

            throw new RestApiResponseException($"Error while creating building: {ex.Message}");
        }
    }
    public async Task<Guid> CreatePersonAsync(FullPersonRequest request, List<CreateFileMetadataRequest> createFileBaseRequests, CancellationToken cancellationToken)
    {
        var uploadedFileIds = new List<Guid>();
        bool hasFiles = createFileBaseRequests?.Count > 0;

        FileType fileType = DetermineFileType(request.IdentityDocumentType);

        try
        {
            if (hasFiles)
            {
                uploadedFileIds = await fileMetadataService.CreateFileBasesAsync(createFileBaseRequests!, fileType, cancellationToken);
            }

            await context.BeginTransactionAsync();
            var lang = LanguageHelper.ToCode(request.Language);

            var person = new Person
            {
                Firstname = new Dictionary<string, string> { [lang] = request.Firstname },
                Lastname = new Dictionary<string, string> { [lang] = request.Lastname },
                Middlename = new Dictionary<string, string> { [lang] = request.Middlename },
                SocialCard = request.SocialCard,
                Birthdate = request.Birthdate,
                PhoneNumber = request.PhoneNumber,
                Email = request.Email,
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
                var registrationAddress = await addressService.CreateAddressAsync(request.RegistrationAddress, cancellationToken);
                person.RegistrationAddressId = registrationAddress.Item1;
                person.RegistrationBrief = registrationAddress.Item2;
            }

            if (request.ResidentialAddress != null)
            {
                var residentialAddress = await addressService.CreateAddressAsync(request.ResidentialAddress, cancellationToken);
                person.ResidentialAddressId = residentialAddress.Item1;
                person.RegistrationBrief = residentialAddress.Item2;
            }

            if (request.Birthplace != null)
            {
                var birthplace = await addressService.CreateAddressAsync(request.Birthplace, cancellationToken);
                person.BirthplaceId = birthplace.Item1;
                person.BirthplaceBrief = birthplace.Item2;
            }

            await context.People.AddAsync(person, cancellationToken);

            await context.BeginTransactionAsync();
            await context.SaveChangesAsync(cancellationToken);

            await personFileBaseService.CreatePersonFileBasesAsync(new CreatePersonFileBasesRequest
            {
                PersonId = person.Id,
                FileBaseIds = uploadedFileIds
            }, cancellationToken);

            await context.CommitTransactionAsync();

            return person.Id;
        }
        catch (Exception ex)
        {
            if (uploadedFileIds.Count > 0)
            {
                var deletionTasks = uploadedFileIds.Select(fileId => fileMetadataService.DeleteFileBaseAsync(fileId, cancellationToken));
                await Task.WhenAll(deletionTasks);
            }

            throw new RestApiResponseException($"Error while creating building: {ex.Message}");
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

    public async Task EnsureLanguageFieldsExistAsync(Guid personId, PersonNameRequest request, CancellationToken cancellationToken)
    {
        var person = await context.People.FindAsync(personId, cancellationToken);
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
            PhoneNumber = person.PhoneNumber,
            Email = person.Email
        };
    }

    private static FileType DetermineFileType(IdentityDocumentType identityDocumentType)
    {
        return identityDocumentType switch
        {
            IdentityDocumentType.Passport => FileType.Passport,
            IdentityDocumentType.BirthCertificate => FileType.BirthCertificate,
            _ => throw new ArgumentException("Invalid IdentityDocumentType.")
        };
    }
}
