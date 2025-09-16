using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Extensions;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Addresses.Models.Commands;
using ArtsakhApp.Application.People.Models.Commands.Shared;
using ArtsakhApp.Application.People.Models.Commands.Update;
using ArtsakhApp.Application.People.Models.Commands.UpsertTranslations;
using ArtsakhApp.Application.PersonFiles.Models.Commands;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People;
public partial class PersonService
{
    public async Task UpdateBasicInfoAsync(Guid? personId, Person? person, PersonBasicCommand request, CancellationToken cancellationToken)
    {
        person ??= await GetPersonByIdAsync(personId, cancellationToken);

        if (personId != null)
            await EnsureValidSocialCardAsync(person, request.IsLocalCitizen, request.SocialCard, cancellationToken);

        UpdatePersonTranslation(person, request);

        if (person.VerificationStatus != VerificationStatus.Approved)
            UpdateBirthdate(person, request.Birthdate);

        context.People.Update(person);
    }

    public async Task UpdatePersonAsync(UpdatePersonCommand request, CancellationToken cancellationToken)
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

            if ((user != null && user.Id == currentUserService.Id) ||
                (user == null && person.CreatedBy == currentUserService.Id))
            {
                canEdit = true;

                if (person.VerificationStatus is not (VerificationStatus.Pending or VerificationStatus.Approved))
                    throw new InvalidOperationException("Person verification status must be Pending or Approved.");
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
            var lang = LanguageHelper.ToCode(personRequest.Language);

            var translation = person.PersonTranslations.FirstOrDefault(t => t.Language == lang);

            await EnsureValidSocialCardAsync(person, personRequest.IsLocalCitizen, personRequest.SocialCard, cancellationToken);

            if (translation == null)
            {
                translation = new PersonTranslation
                {
                    Language = lang,
                    PersonId = person.Id,
                    FirstName = personRequest.FirstName,
                    MiddleName = personRequest.MiddleName,
                    LastName = personRequest.LastName
                };
                person.PersonTranslations.Add(translation);
            }
            else
            {
                translation.FirstName = personRequest.FirstName;
                translation.MiddleName = personRequest.MiddleName;
                translation.LastName = personRequest.LastName;
            }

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
            person.AddressMatches = personRequest.AddressMatches;
            person.TribeName = personRequest.TribeName;
            person.VerificationStatus = VerificationStatus.Pending;

            Guid? resId = await UpsertOrDeleteAddressAsync(
                personRequest.ResidentialAddress,
                person.ResidentialAddressId,
                () => addressService.UpsertAddressAsync(personRequest.ResidentialAddress!, cancellationToken),
                id => addressService.DeleteAddressAsync(id, cancellationToken));

            person.ResidentialAddressId = resId;

            if (personRequest.AddressMatches)
            {
                person.RegistrationAddressId = person.ResidentialAddressId;
                person.RegistrationAddress = person.ResidentialAddress;
            }

            else
            {
                Guid? regId = await UpsertOrDeleteAddressAsync(
                   personRequest.RegistrationAddress,
                   person.RegistrationAddressId,
                   () => addressService.UpsertAddressAsync(personRequest.RegistrationAddress!, cancellationToken),
                   id => addressService.DeleteAddressAsync(id, cancellationToken));

                person.RegistrationAddressId = regId;
            }

            Guid? birthId = await UpsertOrDeleteAddressAsync(
               personRequest.Birthplace,
               person.BirthplaceId,
               () => addressService.UpsertAddressAsync(personRequest.Birthplace!, cancellationToken),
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

    public async Task UpdateLanguageNamesAsync(UpdatePersonNameRequest request, CancellationToken cancellationToken)
    {
        var person = await context.People
            .Include(p => p.PersonTranslations)
            .FirstOrDefaultAsync(p => p.Id == request.PersonId, cancellationToken)
            ?? throw new NotFoundException(nameof(Person), request.PersonId);

        var lang = LanguageHelper.ToCode(request.Language);

        var translation = person.PersonTranslations.FirstOrDefault(t => t.Language == lang);

        if (translation == null)
        {
            translation = new PersonTranslation
            {
                PersonId = person.Id,
                Language = lang,
                FirstName = request.FirstName,
                LastName = request.LastName,
                MiddleName = request.MiddleName
            };
            person.PersonTranslations.Add(translation);
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(request.FirstName))
                translation.FirstName = request.FirstName;

            if (!string.IsNullOrWhiteSpace(request.LastName))
                translation.LastName = request.LastName;

            if (!string.IsNullOrWhiteSpace(request.MiddleName))
                translation.MiddleName = request.MiddleName;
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

    private async Task<Person> GetPersonByIdAsync(Guid? personId, CancellationToken cancellationToken)
    {
        if (personId == null)
            throw new ArgumentException("Either person or personId must be provided.");

        var person = await context.People
            .Include(p => p.PersonTranslations)
            .FirstOrDefaultAsync(p => p.Id == personId.Value, cancellationToken);

        if (person == null)
            throw new RestApiResponseException("Person not found");

        return person;
    }

    private async Task EnsureValidSocialCardAsync(Person person, bool isLocalCitizen, string socialCard, CancellationToken cancellationToken)
    {
        if (!string.Equals(person.SocialCard, socialCard, StringComparison.Ordinal))
        {
            bool hasRelationships = await context.PersonRelationships
                .AnyAsync(r => r.ToPersonId == person.Id, cancellationToken);

            if (hasRelationships)
                throw new RestApiResponseException("SOCIAL_CARD_LINKED_RELATIONSHIPS");
        }

        bool wasLocalCitizen = person.IsLocalCitizen;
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
                person.SocialCard = await GenerateUniqueSocialCardAsync(cancellationToken);
            }
        }
    }

    private void UpdatePersonTranslation(Person person, PersonBasicCommand request)
    {
        var lang = LanguageHelper.ToCode(request.Language);
        person.PersonTranslations ??= new List<PersonTranslation>();

        var translation = person.PersonTranslations
            .FirstOrDefault(t => string.Equals(t.Language, lang, StringComparison.OrdinalIgnoreCase));

        if (translation == null)
        {
            person.PersonTranslations.Add(new PersonTranslation
            {
                Language = lang,
                PersonId = person.Id,
                FirstName = request.FirstName,
                MiddleName = request.MiddleName,
                LastName = request.LastName
            });
        }
        else if (person.VerificationStatus != VerificationStatus.Approved)
        {
            translation.FirstName = request.FirstName;
            translation.MiddleName = request.MiddleName;
            translation.LastName = request.LastName;
        }
    }

    private static void UpdateBirthdate(Person person, string birthdateStr)
    {
        if (DateTime.TryParse(birthdateStr, out var birthdate))
        {
            person.Birthdate = birthdate;
        }
    }

    public async Task ChangeVerificationStatusAsync(ChangeVerificationStatusCommand request, CancellationToken cancellationToken)
    {
        var person = await context.People
            .FirstOrDefaultAsync(u => u.Id == request.EntityId, cancellationToken)
             ?? throw new NotFoundException(nameof(Person), request.EntityId);

        var oldStatus = person.VerificationStatus;

        var newStatus = request.NewStatus;

        if (!currentUserService.IsInRole(Roles.SuperAdmin))
        {
            bool isAdminOrCoordinator = currentUserService.IsInRole(Roles.Admin) ||
                                        currentUserService.IsInRole(Roles.Coordinator);

            bool requiresPermissionCheck = true;

            if (isAdminOrCoordinator && (oldStatus == VerificationStatus.Approved || oldStatus == VerificationStatus.Rejected)
                && (int)newStatus < (int)oldStatus)
            {
                requiresPermissionCheck = false;
            }

            if (requiresPermissionCheck)
            {
                if (newStatus == VerificationStatus.Rejected)
                {
                    if (oldStatus == VerificationStatus.Pending)
                        throw new RestApiResponseException("You cannot reject directly from Pending status.");

                    await permissionCheckerService.EnsureHasAllPermissionsAsync(
                            InformationType.Person,
                            new[] { oldStatus.ToRequiredActionType(), ActionType.Reject },
                            cancellationToken);
                }
                else
                {
                    var requiredActionType = oldStatus.GetRequiredActionType(newStatus);

                    await permissionCheckerService.EnsureHasPermissionAsync(
                        InformationType.Person,
                        requiredActionType,
                        cancellationToken);

                }
            }

            VerificationStatusHelper.ValidateStatusTransition(oldStatus, newStatus, isAdminOrCoordinator);
        }

        await verificationStatusHistoryService.LogStatusChangeAsync(
            person.Id,
            VerificationEntityType.Person,
            oldStatus,
            request.NewStatus,
            request.Comment,
            cancellationToken);

        person.VerificationStatus = request.NewStatus;
        await context.SaveChangesAsync(cancellationToken);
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

    public async Task UpdateCoOwnerAsync(Guid coOwnerId, PersonBasicCommand request, CancellationToken cancellationToken)
    {
        var lang = LanguageHelper.ToCode(request.Language);
        var birthdate = DateTime.TryParse(request.Birthdate, out var dt) ? dt : (DateTime?)null;

        var person = await context.People
            .Include(p => p.PersonTranslations)
            .FirstOrDefaultAsync(p => p.Id == coOwnerId, cancellationToken);

        if (person == null)
        {
            throw new KeyNotFoundException($"Co-owner with Id {coOwnerId} not found.");
        }

        // update base fields
        person.IsLocalCitizen = request.IsLocalCitizen;
        person.Birthdate = birthdate ?? person.Birthdate;

        // only allow updating SocialCard if business rules permit
        if (!string.IsNullOrWhiteSpace(request.SocialCard) && person.SocialCard != request.SocialCard)
        {
            var exists = await context.People
                .AnyAsync(p => p.SocialCard == request.SocialCard && p.Id != coOwnerId, cancellationToken);

            if (exists)
            {
                throw new InvalidOperationException($"A person with SocialCard {request.SocialCard} already exists.");
            }

            person.SocialCard = request.SocialCard;
        }

        // update translations
        var translation = person.PersonTranslations
            .FirstOrDefault(t => t.Language == lang);

        if (translation != null)
        {
            translation.FirstName = request.FirstName;
            translation.MiddleName = request.MiddleName;
            translation.LastName = request.LastName;
        }
        else
        {
            person.PersonTranslations.Add(new PersonTranslation
            {
                Language = lang,
                FirstName = request.FirstName,
                MiddleName = request.MiddleName,
                LastName = request.LastName
            });
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateCoOwnerAsync(UpdateCoOwnerCommand request, CancellationToken cancellationToken)
    {
        var lang = LanguageHelper.ToCode(request.Language);
        var birthdate = DateTime.TryParse(request.Birthdate, out var dt) ? dt : (DateTime?)null;

        var person = await context.People
            .Include(p => p.PersonTranslations)
            .FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Person), request.Id);

        if (await context.Users.AnyAsync(u => u.PersonId == person.Id, cancellationToken))
        {
            throw new InvalidOperationException("Cannot update a person that is linked to a system user.");
        }

        if (string.IsNullOrWhiteSpace(request.SocialCard) && !request.IsLocalCitizen)
        {
            request.SocialCard = await GenerateUniqueSocialCardAsync(cancellationToken);
        }

        var isPreverified = false;
        if (request.IsLocalCitizen && !string.IsNullOrWhiteSpace(request.SocialCard))
        {
            isPreverified = await context.PreverifiedSocialCards
                .AsNoTracking()
                .AnyAsync(p => p.SocialCard == request.SocialCard, cancellationToken);
        }

        person.IsLocalCitizen = request.IsLocalCitizen;
        person.SocialCard = request.SocialCard;
        person.Birthdate = birthdate ?? default;
        person.IsPreverified = isPreverified;

        var translation = person.PersonTranslations.FirstOrDefault(t => t.Language == lang);
        if (translation != null)
        {
            translation.FirstName = request.FirstName;
            translation.MiddleName = request.MiddleName;
            translation.LastName = request.LastName;
        }
        else
        {
            person.PersonTranslations.Add(new PersonTranslation
            {
                Language = lang,
                FirstName = request.FirstName,
                MiddleName = request.MiddleName,
                LastName = request.LastName
            });
        }

        await context.SaveChangesAsync(cancellationToken);
    }
}
