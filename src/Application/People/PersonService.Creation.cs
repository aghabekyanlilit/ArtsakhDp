using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.FileMetadataEntries.Models.Commands;
using ArtsakhApp.Application.People.Models.Commands.Shared;
using ArtsakhApp.Application.PersonFiles.Models.Commands;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;
using Microsoft.AspNetCore.Identity;

namespace ArtsakhApp.Application.People;
public partial class PersonService
{
    public async Task<Guid> StartPersonProfileAsync(PersonBasicCommand request, CancellationToken cancellationToken)
    {
        var lang = LanguageHelper.ToCode(request.Language);
        var birthdate = DateTime.TryParse(request.Birthdate, out var dt) ? dt : (DateTime?)null;

        if (string.IsNullOrWhiteSpace(request.SocialCard) && !request.IsLocalCitizen)
        {
            request.SocialCard = await GenerateUniqueSocialCardAsync(cancellationToken);
        }

        var existingPerson = !string.IsNullOrWhiteSpace(request.SocialCard)
            ? await context.People
                .Include(p => p.PersonTranslations)
                .FirstOrDefaultAsync(p => p.SocialCard == request.SocialCard, cancellationToken)
            : null;

        if (existingPerson != null)
        {
            await UpdateBasicInfoAsync(null, existingPerson, request, cancellationToken);
            return existingPerson.Id;
        }

        var isPreverified = false;
        if (request.IsLocalCitizen && !string.IsNullOrWhiteSpace(request.SocialCard))
        {
            isPreverified = await context.PreverifiedSocialCards
                .AsNoTracking()
                .AnyAsync(p => p.SocialCard == request.SocialCard, cancellationToken);
        }

        var person = new Person
        {
            Id = Guid.NewGuid(),
            IsLocalCitizen = request.IsLocalCitizen,
            SocialCard = request.SocialCard,
            Birthdate = birthdate ?? default,
            IsPreverified = isPreverified,
            PersonTranslations = new List<PersonTranslation>
            {
                new PersonTranslation
                {
                    Language = lang,
                    FirstName = request.FirstName,
                    MiddleName = request.MiddleName,
                    LastName = request.LastName,
                }
            }
        };

        await context.People.AddAsync(person, cancellationToken);

        return person.Id;
    }

    public async Task CompletePersonProfileAsync(PersonExtendedCommand request, List<CreateFileMetadataCommand> createFileMetadataRequests, CancellationToken cancellationToken)
    {
        var user = await context.Users
            .FirstOrDefaultAsync(u => u.Id == currentUserService.Id, cancellationToken) 
            ?? throw new NotFoundException(nameof(User));

        if (user.PersonId == null)
            throw new RestApiResponseException("User does not have a person profile associated.");

        var uploadedFileIds = new List<Guid>();
        bool hasFiles = createFileMetadataRequests?.Count > 0;
        var personId = user.PersonId;

        try
        {
            if (hasFiles)
            {
                uploadedFileIds = await fileMetadataService.CreateFileMetadataEntriesAsync(createFileMetadataRequests!, cancellationToken);
            }

            await context.BeginTransactionAsync();

            var person = await context.People.FindAsync(personId, cancellationToken)
                            ?? throw new NotFoundException(nameof(Person), personId);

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
            person.AddressMatches = request.AddressMatches;
            person.VerificationStatus = VerificationStatus.Pending;
            person.TribeName = request.TribeName;

            if (request.ResidentialAddress != null)
            {
                var id = await addressService.UpsertAddressAsync(request.ResidentialAddress, cancellationToken);
                person.ResidentialAddressId = id;
            }

            if (!request.AddressMatches)
            {
                if (request.RegistrationAddress != null)
                {
                    var id = await addressService.UpsertAddressAsync(request.RegistrationAddress, cancellationToken);
                    person.RegistrationAddressId = id;
                }
            }

            else
            {
                person.RegistrationAddressId = person.ResidentialAddressId;
                person.RegistrationAddress = person.ResidentialAddress;
            }

            if (request.Birthplace != null)
            {
                var id = await addressService.UpsertAddressAsync(request.Birthplace, cancellationToken);
                person.BirthplaceId = id;
            }

            await personFileService.CreatePersonFilesAsync(new CreatePersonFilesCommand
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
                foreach (var fileId in uploadedFileIds)
                {
                    await fileMetadataService.DeleteFileMetadataAsync(fileId, cancellationToken);
                }
            }

            throw new RestApiResponseException($"Error while creating person: {ex.Message}");
        }
    }

    public async Task<Guid> CreatePersonAsync(PersonDetailsCommand request, List<CreateFileMetadataCommand> createFileMetadataRequests, CancellationToken cancellationToken)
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
                IsLocalCitizen = request.IsLocalCitizen,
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
                HasPropertyInArtsakh = request.HasPropertyInArtsakh,
                AddressMatches = request.AddressMatches,
                TribeName = request.TribeName,
                VerificationStatus = VerificationStatus.Pending,
                PersonTranslations = new List<PersonTranslation>
                {
                    new PersonTranslation
                    {
                        Language = lang,
                        FirstName = request.FirstName,
                        MiddleName = request.MiddleName,
                        LastName = request.LastName
                    }
                }
            };

            if (request.ResidentialAddress != null)
            {
                var id = await addressService.UpsertAddressAsync(request.ResidentialAddress, cancellationToken);
                person.ResidentialAddressId = id;
            }

            if (!request.AddressMatches)
            {
                if (request.RegistrationAddress != null)
                {
                    var id = await addressService.UpsertAddressAsync(request.RegistrationAddress, cancellationToken);
                    person.RegistrationAddressId = id;
                }
            }

            else
            {
                person.RegistrationAddressId = person.ResidentialAddressId;
                person.RegistrationAddress = person.ResidentialAddress;
            }

            if (request.Birthplace != null)
            {
                var id = await addressService.UpsertAddressAsync(request.Birthplace, cancellationToken);
                person.BirthplaceId = id;
            }

            await context.People.AddAsync(person, cancellationToken);

            await context.BeginTransactionAsync();
            await context.SaveChangesAsync(cancellationToken);

            await personFileService.CreatePersonFilesAsync(new CreatePersonFilesCommand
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
                foreach (var fileId in uploadedFileIds)
                {
                    await fileMetadataService.DeleteFileMetadataAsync(fileId, cancellationToken);
                }
            }

            throw new RestApiResponseException($"Error while creating person: {ex.Message}");
        }
    }

    public async Task<Guid> CreateCoOwnerAsync(PersonBasicCommand request, CancellationToken cancellationToken)
    {
        var lang = LanguageHelper.ToCode(request.Language);
        var birthdate = DateTime.TryParse(request.Birthdate, out var dt) ? dt : (DateTime?)null;

        if (string.IsNullOrWhiteSpace(request.SocialCard) && !request.IsLocalCitizen)
        {
            request.SocialCard = await GenerateUniqueSocialCardAsync(cancellationToken);
        }

        var existingPerson = !string.IsNullOrWhiteSpace(request.SocialCard)
            ? await context.People
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.SocialCard == request.SocialCard, cancellationToken)
            : null;

        if (existingPerson != null)
        {
            throw new InvalidOperationException($"A person with SocialCard {request.SocialCard} already exists.");
        }

        var isPreverified = false;
        if (request.IsLocalCitizen && !string.IsNullOrWhiteSpace(request.SocialCard))
        {
            isPreverified = await context.PreverifiedSocialCards
                .AsNoTracking()
                .AnyAsync(p => p.SocialCard == request.SocialCard, cancellationToken);
        }

        var person = new Person
        {
            Id = Guid.NewGuid(),
            IsLocalCitizen = request.IsLocalCitizen,
            SocialCard = request.SocialCard,
            Birthdate = birthdate ?? default,
            IsPreverified = isPreverified,
            PersonTranslations = new List<PersonTranslation>
            {
                new PersonTranslation
                {
                    Language = lang,
                    FirstName = request.FirstName,
                    MiddleName = request.MiddleName,
                    LastName = request.LastName,
                }
            }
        };

        await context.People.AddAsync(person, cancellationToken);

        return person.Id;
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
