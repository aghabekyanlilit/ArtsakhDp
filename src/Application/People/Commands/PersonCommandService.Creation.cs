using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.FileMetadataEntries.Models.Commands;
using ArtsakhApp.Application.People.Models.Commands.Create;
using ArtsakhApp.Application.People.Models.Commands.Shared;
using ArtsakhApp.Application.PersonFiles.Models.Commands;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People.Commands;
public partial class PersonCommandService
{
    public async Task<Guid> StartPersonProfileAsync(
       PersonBasicCommand request,
       CancellationToken cancellationToken)
    {
        var lang = LanguageHelper.ToCode(request.Name.Language);
        var birthdate = DateTime.TryParse(request.Birthdate, out var dt) ? dt : (DateTime?)null;

        if (string.IsNullOrWhiteSpace(request.SocialCard) && !request.IsLocalCitizen)
        {
            request.SocialCard = await codeGenerator.GenerateUniqueSocialCardAsync(cancellationToken);
        }

        var existingPerson = !string.IsNullOrWhiteSpace(request.SocialCard)
            ? await context.People
                .Include(p => p.PersonTranslations)
                .FirstOrDefaultAsync(p => p.SocialCard == request.SocialCard, cancellationToken)
            : null;

        if (existingPerson is not null)
        {
            UpdateBasicInfo(existingPerson, request, cancellationToken);
            return existingPerson.Id;
        }

        bool isPreverified = request.IsLocalCitizen
            && !string.IsNullOrWhiteSpace(request.SocialCard)
            && await context.PreverifiedSocialCards
                .AsNoTracking()
                .AnyAsync(p => p.SocialCard == request.SocialCard, cancellationToken);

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
                    FirstName = request.Name.FirstName,
                    MiddleName = request.Name.MiddleName,
                    LastName = request.Name.LastName,
                }
            }
        };

        await context.People.AddAsync(person, cancellationToken);

        await actionHistoryService.CreateAsync(
           entityId: person.Id,
           entityType: EntityType.Person,
           eventType: HistoryEventType.Create,
           comment: "PERSON_CREATED",
           targetDisplayName: person.SocialCard,
           cancellationToken: cancellationToken);

        return person.Id;
    }

    public async Task<(Guid PersonId, string DisplayName)> CreateFamilyMemberAsync(
        UpsertFamilyMemberCommand request,
        List<CreateFileMetadataCommand> createFileMetadataRequests,
        CancellationToken cancellationToken)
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
            var lang = LanguageHelper.ToCode(request.Basic.Name.Language);

            string socialCard = request.Basic.IsLocalCitizen
                ? request.Basic.SocialCard
                : await codeGenerator.GenerateUniqueSocialCardAsync(cancellationToken);

            bool isPreverified = false;
            if (request.Basic.IsLocalCitizen)
            {
                isPreverified = await context.PreverifiedSocialCards
                    .AsNoTracking()
                    .AnyAsync(p => p.SocialCard == socialCard, cancellationToken);
            }

            var person = new Person
            {
                IsLocalCitizen = request.Basic.IsLocalCitizen,
                SocialCard = socialCard,
                IsPreverified = isPreverified,
                Birthdate = Convert.ToDateTime(request.Basic.Birthdate),

                IdentityDocumentType = request.Identity.IdentityDocumentType,
                IdentityDocumentNumber = request.Identity.IdentityDocumentNumber,
                DocumentIssueDate = Convert.ToDateTime(request.Identity.DocumentIssueDate),
                DocumentExpiryDate = Convert.ToDateTime(request.Identity.DocumentExpiryDate),
                DocumentIssuer = request.Identity.DocumentIssuer,
                Gender = request.Identity.Gender,

                Education = request.Common?.Education,
                Degree = request.Common?.Degree,
                Profession = request.Common?.Profession,
                Occupation = request.Common?.Occupation,
                StudyInstitution = request.Common?.StudyInstitution,
                HealthCondition = request.Common?.HealthCondition,
                DependentsCount = request.Common?.DependentsCount,
                FatherTribeName = request.Common?.FatherTribeName,
                MotherTribeName = request.Common?.MotherTribeName,
                AddressMatches = request.Address.AddressMatches,
                VerificationStatus = VerificationStatus.Pending,
                PersonTranslations = new List<PersonTranslation>
                {
                    new PersonTranslation
                    {
                        Language = lang,
                        FirstName = request.Basic.Name.FirstName,
                        MiddleName = request.Basic.Name.MiddleName,
                        LastName = request.Basic.Name.LastName
                    }
                }
            };

            if (request.Address.ResidentialAddress != null)
            {
                var id = await addressService.UpsertAddressAsync(request.Address.ResidentialAddress, cancellationToken);
                person.ResidentialAddressId = id;
            }

            if (!request.Address.AddressMatches)
            {
                if (request.Address.RegistrationAddress != null)
                {
                    var id = await addressService.UpsertAddressAsync(request.Address.RegistrationAddress, cancellationToken);
                    person.RegistrationAddressId = id;
                }
            }

            else
            {
                person.RegistrationAddressId = person.ResidentialAddressId;
                person.RegistrationAddress = person.ResidentialAddress;
            }

            if (request.Address.Birthplace != null)
            {
                var id = await addressService.UpsertAddressAsync(request.Address.Birthplace, cancellationToken);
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

            return (person.Id, person.SocialCard);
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
}
