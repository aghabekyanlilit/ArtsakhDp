using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Addresses.Models.Commands;
using ArtsakhApp.Application.People.Models.Commands.Create;
using ArtsakhApp.Application.People.Models.Commands.Update;
using ArtsakhApp.Application.People.Models.Commands.UpsertTranslations;
using ArtsakhApp.Application.PersonFiles.Models.Commands;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People.Commands;
public partial class PersonCommandService
{
    //public Task UpdateBasicInfo(
    //    Person person,
    //    PersonBasicCommand request,
    //    CancellationToken cancellationToken)
    //{
    //    var lang = LanguageHelper.ToCode(request.Name.Language);
    //    person.PersonTranslations ??= new List<PersonTranslation>();

    //    var translation = person.PersonTranslations
    //        .FirstOrDefault(t => string.Equals(t.Language, lang, StringComparison.OrdinalIgnoreCase));

    //    if (translation == null)
    //    {
    //        person.PersonTranslations.Add(new PersonTranslation
    //        {
    //            Language = lang,
    //            PersonId = person.Id,
    //            FirstName = request.Name.FirstName,
    //            MiddleName = request.Name.MiddleName,
    //            LastName = request.Name.LastName
    //        });
    //    }
    //    else
    //    {
    //        translation.FirstName = request.Name.FirstName;
    //        translation.MiddleName = request.Name.MiddleName;
    //        translation.LastName = request.Name.LastName;
    //    }

    //    if (DateTime.TryParse(request.Birthdate, out var birthdate))
    //    {
    //        person.Birthdate = birthdate;
    //    }

    //    context.People.Update(person);
    //    return Task.CompletedTask;
    //    //await actionHistoryService.CreateAsync(
    //    //    entityId: person.Id,
    //    //    entityType: EntityType.Person,
    //    //    eventType: HistoryEventType.Update,
    //    //    comment: "PERSON_UPDATED",
    //    //    targetDisplayName: person.SocialCard,
    //    //    cancellationToken: cancellationToken);
    //}

    public async Task<string> UpdatePersonAsync(
        UpdatePersonCommand request,
        CancellationToken cancellationToken)
    {
        var uploadedFileIds = new List<Guid>();
        bool hasFiles = request.CreateFileMetadataRequests?.Count > 0;

        try
        {
            var person = await context.People
                .Include(p => p.PersonTranslations)
                .Include(p => p.RegistrationAddress)
                .Include(p => p.ResidentialAddress)
                .Include(p => p.Birthplace)
                .FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken)
                ?? throw new NotFoundException(nameof(Person), request.Id!);

            var user = await context.Users
                .FirstOrDefaultAsync(u => u.PersonId == request.Id, cancellationToken);

            var canEdit = false;
            var isFamilyMemberEdit = false;

            if (currentUserService.IsCustomer())
            {
                if (user != null && user.Id == currentUserService.Id)
                {
                    canEdit = true;

                    if (person.VerificationStatus != VerificationStatus.None &&
                        user.PreferredLanguage != request.PersonDetailsRequest.Basic.Name.Language)
                    {
                        user.PreferredLanguage = request.PersonDetailsRequest.Basic.Name.Language;
                    }

                    if (person.VerificationStatus is not (
                        VerificationStatus.None
                        or VerificationStatus.Pending
                        or VerificationStatus.Approved))
                        throw new InvalidOperationException("Person verification status must be either None, Pending, or Approved.");
                }
                else if (user == null)
                {
                    var isCreator = person.CreatedBy == currentUserService.Id;
                    var isOwner = person.OwnerPersonId == currentUserService.PersonId;

                    if (isCreator || isOwner)
                    {
                        canEdit = true;
                        isFamilyMemberEdit = true;

                        var currentUserPerson = await context.People
                            .FirstOrDefaultAsync(u => u.Id == currentUserService.PersonId, cancellationToken)
                            ?? throw new NotFoundException(nameof(Person), currentUserService.PersonId ?? Guid.Empty);

                        if (currentUserPerson.VerificationStatus is not (
                            VerificationStatus.Pending
                            or VerificationStatus.Approved))
                            throw new InvalidOperationException("Account verification status must be either Pending, or Approved.");
                    }
                }
            }
            else
            {
                await permissionCheckerService.EnsureHasPermissionAsync(
                    InformationType.Person,
                    ActionType.Edit,
                    cancellationToken);

                canEdit = true;
            }

            if (!canEdit)
            {
                throw new InvalidOperationException("You do not have permission to edit this person's data.");
            }

            if (hasFiles)
            {
                uploadedFileIds = await fileMetadataService.CreateFileMetadataEntriesAsync(request.CreateFileMetadataRequests!, cancellationToken);
            }

            await context.BeginTransactionAsync();

            var personRequest = request.PersonDetailsRequest;

            if (personRequest.Basic != null)
            {
                var lang = LanguageHelper.ToCode(personRequest.Basic.Name.Language);
                var translation = person.PersonTranslations.FirstOrDefault(t => t.Language == lang);

                await EnsureValidSocialCardAsync(
                    person,
                    personRequest.Identity.IsLocalCitizen,
                    personRequest.Identity.SocialCard, cancellationToken);

                if (translation == null)
                {
                    translation = new PersonTranslation
                    {
                        Language = lang,
                        PersonId = person.Id,
                        FirstName = personRequest.Basic.Name.FirstName,
                        MiddleName = personRequest.Basic.Name.MiddleName,
                        LastName = personRequest.Basic.Name.LastName
                    };
                    person.PersonTranslations.Add(translation);
                }
                else
                {
                    translation.FirstName = personRequest.Basic.Name.FirstName;
                    translation.MiddleName = personRequest.Basic.Name.MiddleName;
                    translation.LastName = personRequest.Basic.Name.LastName;
                }

                person.Birthdate = Convert.ToDateTime(personRequest.Basic.Birthdate);
            }

            person.IdentityDocumentType = personRequest.Identity.IdentityDocumentType;
            person.IdentityDocumentNumber = personRequest.Identity.IdentityDocumentNumber;
            person.DocumentIssueDate = Convert.ToDateTime(personRequest.Identity.DocumentIssueDate);
            person.DocumentExpiryDate = Convert.ToDateTime(personRequest.Identity.DocumentExpiryDate);
            person.DocumentIssuer = personRequest.Identity.DocumentIssuer;
            person.Gender = personRequest.Identity.Gender;

            if (personRequest.Common is not null)
            {
                person.Education = personRequest.Common.Education;
                person.Degree = personRequest.Common.Degree;
                person.Profession = personRequest.Common.Profession;
                person.Occupation = personRequest.Common.Occupation;
                person.StudyInstitution = personRequest.Common.StudyInstitution;
                person.HealthCondition = personRequest.Common.HealthCondition;
                person.DependentsCount = personRequest.Common.DependentsCount;
                person.FatherTribeName = personRequest.Common.FatherTribeName;
                person.MotherTribeName = personRequest.Common.MotherTribeName;
            }

            if (personRequest.Specific is not null)
            {
                person.IsWillingToReturnToHomeland = personRequest.Specific.IsWillingToReturnToHomeland;
                person.ReturnToHomelandComment = personRequest.Specific.ReturnToHomelandComment;
                person.NeedsFinancialAssistance = personRequest.Specific.NeedsFinancialAssistance;
                person.FinancialAssistanceNeedComment = personRequest.Specific.FinancialAssistanceNeedComment;
                person.IsWillingToProvideFinancialAssistance = personRequest.Specific.IsWillingToProvideFinancialAssistance;
                person.FinancialAssistanceOfferComment = personRequest.Specific.FinancialAssistanceOfferComment;
                person.HasPropertyInArtsakh = personRequest.Specific.HasPropertyInArtsakh;
            }

            person.AddressMatches = personRequest.Address.AddressMatches;
           
            person.VerificationStatus = VerificationStatus.Pending;

            Guid? resId = await UpsertOrDeleteAddressAsync(
                personRequest.Address.ResidentialAddress,
                person.ResidentialAddressId,
                () => addressService.UpsertAddressAsync(personRequest.Address.ResidentialAddress!, cancellationToken),
                id => addressService.DeleteAddressAsync(id, cancellationToken));

            person.ResidentialAddressId = resId;

            if (personRequest.Address.AddressMatches)
            {
                person.RegistrationAddressId = person.ResidentialAddressId;
                person.RegistrationAddress = person.ResidentialAddress;
            }

            else
            {
                Guid? regId = await UpsertOrDeleteAddressAsync(
                   personRequest.Address.RegistrationAddress,
                   person.RegistrationAddressId,
                   () => addressService.UpsertAddressAsync(personRequest.Address.RegistrationAddress!, cancellationToken),
                   id => addressService.DeleteAddressAsync(id, cancellationToken));

                person.RegistrationAddressId = regId;
            }

            Guid? birthId = await UpsertOrDeleteAddressAsync(
               personRequest.Address.Birthplace,
               person.BirthplaceId,
               () => addressService.UpsertAddressAsync(personRequest.Address.Birthplace!, cancellationToken),
               id => addressService.DeleteAddressAsync(id, cancellationToken));

            person.BirthplaceId = birthId;

            await context.SaveChangesAsync(cancellationToken);


            //if (request.DeletedFileMetadataIds?.Count > 0)
            //{
            //    var deleteRequest = new DeletePersonFilesCommand
            //    {
            //        PersonId = person.Id,
            //        FileMetadataIds = request.DeletedFileMetadataIds
            //    };
            //    await personFileService.DeletePersonFilesAsync(deleteRequest, cancellationToken);
            //}

            if (hasFiles)
            {
                await personFileService.CreatePersonFilesAsync(new CreatePersonFilesCommand
                {
                    PersonId = person.Id,
                    FileMetadataIds = uploadedFileIds
                }, cancellationToken);
            }

            await context.CommitTransactionAsync();

            if (!isFamilyMemberEdit)
            {
                await actionHistoryService.CreateAsync(
                  entityId: person.Id,
                  entityType: EntityType.Person,
                  eventType: HistoryEventType.Updated,
                  comment: "PERSON_UPDATED",
                  targetDisplayName: person.SocialCard,
                  cancellationToken: cancellationToken);
            }

            return person.SocialCard!;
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

            throw new RestApiResponseException($"Error while updating person: {ex.Message}");
        }
    }

    public async Task UpdateLanguageNamesAsync(UpdatePersonNameCommand request, CancellationToken cancellationToken)
    {
        var person = await context.People
            .Include(p => p.PersonTranslations)
            .FirstOrDefaultAsync(p => p.Id == request.PersonId, cancellationToken)
            ?? throw new NotFoundException(nameof(Person), request.PersonId);

        var lang = LanguageHelper.ToCode(request.Name.Language);

        var translation = person.PersonTranslations.FirstOrDefault(t => t.Language == lang);

        if (translation == null)
        {
            translation = new PersonTranslation
            {
                PersonId = person.Id,
                Language = lang,
                FirstName = request.Name.FirstName,
                LastName = request.Name.LastName,
                MiddleName = request.Name.MiddleName
            };
            person.PersonTranslations.Add(translation);
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(request.Name.FirstName))
                translation.FirstName = request.Name.FirstName;

            if (!string.IsNullOrWhiteSpace(request.Name.LastName))
                translation.LastName = request.Name.LastName;

            if (!string.IsNullOrWhiteSpace(request.Name.MiddleName))
                translation.MiddleName = request.Name.MiddleName;
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    private static async Task<Guid?> UpsertOrDeleteAddressAsync(
        UpsertAddressCommand? newAddress,
        Guid? currentAddressId,
        Func<Task<Guid>> upsertFunc,
        Func<Guid, Task> deleteFunc)
    {
        if (newAddress != null)
        {
            var id = await upsertFunc();
            return id;
        }
        else if (currentAddressId.HasValue)
        {
            await deleteFunc(currentAddressId.Value);
        }

        return null;
    }

    private async Task EnsureValidSocialCardAsync(
        Person person,
        bool isLocalCitizen,
        string socialCard,
        CancellationToken cancellationToken)
    {
        if (!string.Equals(person.SocialCard, socialCard, StringComparison.Ordinal))
        {
            bool hasRelationships = await context.PersonRelationships
                .AnyAsync(r => r.ToPersonId == person.Id, cancellationToken);

            if (hasRelationships)
                throw new RestApiResponseException("SOCIAL_CARD_LINKED_RELATIONSHIPS");
        }

        bool wasLocalCitizen = person.IsLocalCitizen == true;
        person.IsLocalCitizen = isLocalCitizen;

        if (isLocalCitizen)
        {
            person.IsPreverified = await context.PreverifiedSocialCards
                .AsNoTracking()
                .AnyAsync(p => p.SocialCard == socialCard, cancellationToken);

            person.SocialCard = socialCard;
        }
        else
        {
            person.IsPreverified = false;

            if (wasLocalCitizen)
            {
                person.SocialCard = await codeGenerator.GenerateUniqueSocialCardAsync(cancellationToken);
            }
        }
    }

    public async Task ChangeVerificationStatusAsync(ChangeVerificationStatusCommand request, CancellationToken cancellationToken)
    {
        await verificationManager.ChangeStatusAsync<Person>(
          request,
          InformationType.Person,
          VerificationEntityType.Person,
          cancellationToken);
    }

    public async Task UpsertPersonTranslationsAsync(
        UpsertPersonTranslationsCommand request,
        CancellationToken cancellationToken)
    {
        await permissionCheckerService.EnsureHasAnyPermissionAsync(
             InformationType.Person,
             [ActionType.Edit, ActionType.Process, ActionType.Review],
             cancellationToken);

        var person = await context.People
            .Include(p => p.PersonTranslations)
            .FirstOrDefaultAsync(p => p.Id == request.PersonId, cancellationToken)
            ?? throw new NotFoundException(nameof(Person), request.PersonId);

        if (person.VerificationStatus != VerificationStatus.InProgress &&
            person.VerificationStatus != VerificationStatus.UnderReview)
        {
            throw new InvalidOperationException("Person verification status must be InProgress or UnderReview.");
        }

        foreach (var dto in request.Translations)
        {
            if (string.IsNullOrWhiteSpace(dto.FirstName) ||
                string.IsNullOrWhiteSpace(dto.LastName))
            {
                continue;
            }

            var langCode = LanguageHelper.ToCode(dto.Language);

            var translation = person.PersonTranslations
                .FirstOrDefault(t => string.Equals(t.Language, langCode, StringComparison.OrdinalIgnoreCase));

            if (translation == null)
            {
                person.PersonTranslations.Add(new PersonTranslation
                {
                    PersonId = person.Id,
                    Language = langCode,
                    FirstName = dto.FirstName,
                    MiddleName = dto.MiddleName,
                    LastName = dto.LastName
                });
            }
            else
            {
                translation.FirstName = dto.FirstName;
                translation.MiddleName = dto.MiddleName;
                translation.LastName = dto.LastName;
            }
        }

        await context.SaveChangesAsync(cancellationToken);
    }
}
