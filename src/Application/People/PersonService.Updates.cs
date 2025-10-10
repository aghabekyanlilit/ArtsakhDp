using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Extensions;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Addresses.Models.Commands;
using ArtsakhApp.Application.People.Models.Commands.Create;
using ArtsakhApp.Application.People.Models.Commands.Update;
using ArtsakhApp.Application.People.Models.Commands.UpsertTranslations;
using ArtsakhApp.Application.PersonFiles.Models.Commands;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People;
public partial class PersonService
{
    public void UpdateBasicInfo(
        Person person, 
        PersonBasicCommand request, 
        CancellationToken cancellationToken)
    {
        var lang = LanguageHelper.ToCode(request.Name.Language);
        person.PersonTranslations ??= new List<PersonTranslation>();

        var translation = person.PersonTranslations
            .FirstOrDefault(t => string.Equals(t.Language, lang, StringComparison.OrdinalIgnoreCase));

        if (translation == null)
        {
            person.PersonTranslations.Add(new PersonTranslation
            {
                Language = lang,
                PersonId = person.Id,
                FirstName = request.Name.FirstName,
                MiddleName = request.Name.MiddleName,
                LastName = request.Name.LastName
            });
        }
        else
        {
            translation.FirstName = request.Name.FirstName;
            translation.MiddleName = request.Name.MiddleName;
            translation.LastName = request.Name.LastName;
        }

        if (DateTime.TryParse(request.Birthdate, out var birthdate))
        {
            person.Birthdate = birthdate;
        }

        context.People.Update(person);
    }

    public async Task UpdatePersonAsync(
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
            else if (user == null && person.CreatedBy == currentUserService.Id)
            {
                canEdit = true;
                var createdBy = await context.People
                    .FirstOrDefaultAsync(u => u.Id == currentUserService.PersonId, cancellationToken)
                    ?? throw new NotFoundException(nameof(Person), request.Id!);

                if (createdBy.VerificationStatus is not (
                    VerificationStatus.Pending
                    or VerificationStatus.Approved))
                    throw new InvalidOperationException("Account verification status must be either Pending, or Approved.");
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
                    personRequest.Basic.IsLocalCitizen, 
                    personRequest.Basic.SocialCard, cancellationToken);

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

            person.Education = personRequest.Common.Education;
            person.Degree = personRequest.Common.Degree;
            person.Profession = personRequest.Common.Profession;
            person.Occupation = personRequest.Common.Occupation;
            person.StudyInstitution = personRequest.Common.StudyInstitution;
            person.HealthCondition = personRequest.Common.HealthCondition;
            person.DependentsCount = personRequest.Common.DependentsCount;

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
            person.TribeName = personRequest.Common.TribeName;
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
        //if (!string.Equals(person.SocialCard, socialCard, StringComparison.Ordinal))
        //{
        //    bool hasRelationships = await context.PersonRelationships
        //        .AnyAsync(r => r.ToPersonId == person.Id, cancellationToken);

        //    if (hasRelationships)
        //        throw new RestApiResponseException("SOCIAL_CARD_LINKED_RELATIONSHIPS");
        //}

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
                person.SocialCard = await codeGenerator.GenerateUniqueSocialCardAsync(cancellationToken);
            }
        }
    }

    public async Task ChangeVerificationStatusAsync(ChangeVerificationStatusCommand request, CancellationToken cancellationToken)
    {
        var person = await context.People
            .FirstOrDefaultAsync(u => u.Id == request.EntityId, cancellationToken)
             ?? throw new NotFoundException(nameof(Person), request.EntityId);

        var oldStatus = person.VerificationStatus;

        var newStatus = request.NewStatus;

        bool isAdminOrCoordinator = currentUserService.IsInRole(Roles.Admin) ||
                               currentUserService.IsInRole(Roles.Coordinator) ||
                               currentUserService.IsInRole(Roles.SuperAdmin);

        if (!currentUserService.IsInRole(Roles.SuperAdmin))
        {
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

                    if (oldStatus == VerificationStatus.Approved && isAdminOrCoordinator)
                    {
                        await permissionCheckerService.EnsureHasPermissionAsync(
                            InformationType.Person,
                            ActionType.Reject,
                            cancellationToken);
                    }
                    else
                    {
                        await permissionCheckerService.EnsureHasAllPermissionsAsync(
                            InformationType.Person,
                            new[] { oldStatus.ToRequiredActionType(), ActionType.Reject },
                            cancellationToken);
                    }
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
        }
        else 
        {
            if (oldStatus == VerificationStatus.None || newStatus == VerificationStatus.None)
            {
                throw new InvalidOperationException("Cannot set status to None or change from None.");
            }
        }

        VerificationStatusHelper.ValidateStatusTransition(oldStatus, newStatus, isAdminOrCoordinator);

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
}
