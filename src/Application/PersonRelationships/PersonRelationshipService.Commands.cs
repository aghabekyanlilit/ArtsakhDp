using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.FileMetadataEntries.Models.Commands;
using ArtsakhApp.Application.People.Models.Commands.Shared;
using ArtsakhApp.Application.People.Models.Commands.Update;
using ArtsakhApp.Application.PersonRelationships.Models.Commands;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.PersonRelationships;
public partial class PersonRelationshipService
{
    public async Task<Result> AttachFamilyMemberAsync(
        AttachFamilyMemberRequest request, 
        CancellationToken cancellationToken)
    {
        var ownerPersonId = request.OwnerPersonId ?? CurrentPersonId;

        var currentFamilyCount = await context.PersonRelationships
            .CountAsync(r => r.FromPersonId == ownerPersonId, cancellationToken);

        if (currentFamilyCount > ConstantVariables.MaxFamilyMembersPerUser)
        {
            return AppErrors.PersonRelationshipErrors.MaxFamilyMembersReached;
        }

        await ValidateOwnerPersonForFamilyMemberAsync(
            familyMemberId: request.PersonId,
            ownerPersonId: request.OwnerPersonId,
            cancellationToken: cancellationToken);

        var person = await context.People
            .FirstOrDefaultAsync(p => p.Id == request.PersonId, cancellationToken)
             ?? throw new NotFoundException(nameof(Person), request.PersonId);

        var alreadyAttached = await context.PersonRelationships
           .AnyAsync(r =>
               r.FromPersonId == ownerPersonId &&
               r.ToPersonId == request.PersonId,
               cancellationToken);

        if (alreadyAttached)
            return AppErrors.PersonRelationshipErrors.AlreadyAttached;

        var relationship = CreatePersonRelationship(ownerPersonId, request.PersonId, request.RelationshipType, request.Language);
        context.PersonRelationships.Add(relationship);
        await context.SaveChangesAsync(cancellationToken);

        await actionHistoryService.CreateAsync(
               entityId: request.PersonId,
               entityType: EntityType.FamilyMember,
               eventType: HistoryEventType.Attached,
               targetDisplayName: person.SocialCard,
               cancellationToken: cancellationToken
        );

        return Result.Success();
    }

    public async Task<Result> AddFamilyMemberAsync(
        AddFamilyMemberCommand request,
        List<CreateFileMetadataCommand> createFileRequests,
        CancellationToken cancellationToken)
    {
        var ownerPersonId = request.OwnerPersonId ?? CurrentPersonId;

        var currentFamilyCount = await context.PersonRelationships
           .CountAsync(r => r.FromPersonId == ownerPersonId, cancellationToken);

        if (currentFamilyCount > ConstantVariables.MaxFamilyMembersPerUser)
        {
            return AppErrors.PersonRelationshipErrors.MaxFamilyMembersReached;
        }

        await ValidateOwnerPersonForFamilyMemberAsync(
            request.Person.Identity.SocialCard,
            ownerPersonId: ownerPersonId,
            cancellationToken: cancellationToken);

        var personRequest = request.Person;

        var (familyMemberId, displayName) = await personCommandService.CreateFamilyMemberAsync(personRequest, createFileRequests, ownerPersonId, cancellationToken);

        var relationship = CreatePersonRelationship(
            ownerPersonId,
            familyMemberId,
            request.RelationshipType,
            request.Person.Basic.Name.Language);

        context.PersonRelationships.Add(relationship);

        await context.SaveChangesAsync(cancellationToken);

        await actionHistoryService.CreateAsync(
               entityId: familyMemberId,
               entityType: EntityType.FamilyMember,
               eventType: HistoryEventType.Created,
               targetDisplayName: displayName,
               cancellationToken: cancellationToken
        );

        return Result.Success();
    }

    public async Task<Result> UpdateFamilyMemberAsync(
        UpdateFamilyMemberCommand request,
        List<CreateFileMetadataCommand> createFileRequests,
        CancellationToken cancellationToken)
    {
        if (currentUserService.IsInRole(Roles.Customer))
        {
            await ValidateOwnerPersonForFamilyMemberAsync(request.PersonRequest.Identity.SocialCard, cancellationToken: cancellationToken);
        }

        var fromPersonId = request.FromPersonId ?? CurrentPersonId;

        var relationship = await context.PersonRelationships
            .FirstOrDefaultAsync(r => r.FromPersonId == fromPersonId && r.ToPersonId == request.ToPersonId, cancellationToken)
            ?? throw new NotFoundException(nameof(PersonRelationship), request.ToPersonId);

        var updateRequest = new UpdatePersonCommand
        {
            Id = request.ToPersonId,
            PersonDetailsRequest = MapToPersonDetails(request.PersonRequest),
            CreateFileMetadataRequests = createFileRequests,
        };

        var socialCard = await personCommandService.UpdatePersonAsync(updateRequest, cancellationToken);

        relationship.RelationshipType = request.RelationshipType;
        relationship.Language = request.PersonRequest.Basic.Name.Language;

        await context.SaveChangesAsync(cancellationToken);

        await actionHistoryService.CreateAsync(
               entityId: request.ToPersonId,
               entityType: EntityType.FamilyMember,
               eventType: HistoryEventType.Updated,
               targetDisplayName: socialCard,
               cancellationToken: cancellationToken
        );

        return Result.Success();
    }

    private PersonRelationship CreatePersonRelationship(Guid fromPersonId, Guid toPersonId, RelationshipType relationshipType, Language language)
    {
        return new PersonRelationship
        {
            FromPersonId = fromPersonId,
            ToPersonId = toPersonId,
            RelationshipType = relationshipType,
            Language = language,
        };
    }

    public async Task<Result> UpdateRelationshipTypeAsync(
        UpdateRelationshipTypeCommand request,
        CancellationToken cancellationToken)
    {
        if (currentUserService.IsInRole(Roles.Customer))
        {
            await ValidateOwnerPersonForFamilyMemberAsync(cancellationToken: cancellationToken);
        }
        else
        {
            await permissionCheckerService.EnsureHasPermissionAsync(
                InformationType.Person,
                ActionType.Edit,
                cancellationToken);
        }

        var fromPersonId = request.FromPersonId ?? CurrentPersonId;

        var relationship = await context.PersonRelationships
            .FirstOrDefaultAsync(r => r.FromPersonId == fromPersonId && r.ToPersonId == request.ToPersonId, cancellationToken)
            ?? throw new NotFoundException(nameof(PersonRelationship), request.ToPersonId);

        relationship.RelationshipType = request.RelationshipType;

        await context.SaveChangesAsync(cancellationToken);

        await actionHistoryService.CreateAsync(
               entityId: relationship.Id,
               entityType: EntityType.PersonRelationship,
               eventType: HistoryEventType.Updated,
               targetDisplayName: request.ToPersonId.ToString(),
               cancellationToken: cancellationToken
        );

        return Result.Success();
    }

    private async Task ValidateOwnerPersonForFamilyMemberAsync(
       string? familyMemberSocialCard = null,
       Guid? familyMemberId = null,
       Guid? ownerPersonId = null,
       CancellationToken cancellationToken = default)
    {
        var personId = ownerPersonId ?? CurrentPersonId;

        var owner = await context.People
            .Where(p => p.Id == personId)
            .Select(p => new { p.VerificationStatus, p.SocialCard })
            .FirstOrDefaultAsync(cancellationToken);

        if (owner == null)
            throw new RestApiResponseException("Owner not found.");

        if (currentUserService.IsCustomer())
        {
            if (owner.VerificationStatus != VerificationStatus.Approved)
                throw new RestApiResponseException("The owner's profile must be approved before managing family members.");
        }

        if (!string.IsNullOrWhiteSpace(familyMemberSocialCard) && familyMemberSocialCard == owner.SocialCard)
            throw new RestApiResponseException("A person cannot be added as their own family member.");

        if (familyMemberId.HasValue && familyMemberId.Value == personId)
            throw new RestApiResponseException("A person cannot be attached as their own family member.");
    }

    private static PersonDetailsCommand MapToPersonDetails(UpsertFamilyMemberCommand request)
    {
        return new PersonDetailsCommand
        {
            Basic = request.Basic,
            Identity = request.Identity,
            Address = request.Address,
            Common = request.Common,
        };
    }

    public async Task DeletePersonRelationshipAsync(Guid personRelationshipId, CancellationToken cancellationToken)
    {
        var relationship = await context.PersonRelationships
            .FirstOrDefaultAsync(r => r.Id == personRelationshipId, cancellationToken)
            ?? throw new NotFoundException(nameof(PersonRelationship), personRelationshipId);

        var fromPersonId = relationship.FromPersonId;
        var toPersonId = relationship.ToPersonId;

        context.PersonRelationships.Remove(relationship);
        await context.SaveChangesAsync(cancellationToken);

        var fromPerson = await context.People
            .Where(p => p.Id == fromPersonId)
            .Select(p => p.SocialCard)
            .FirstOrDefaultAsync(cancellationToken);

        var toPerson = await context.People
            .Where(p => p.Id == toPersonId)
            .Select(p => p.SocialCard)
            .FirstOrDefaultAsync(cancellationToken);

        var targetDisplayName = $"From:{fromPerson} To:{toPerson}";

        await actionHistoryService.CreateAsync(
               entityId: personRelationshipId,
               entityType: EntityType.PersonRelationship,
               eventType: HistoryEventType.Deleted,
               targetDisplayName: targetDisplayName,
               cancellationToken: cancellationToken
        );
    }
}
