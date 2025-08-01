using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.FileMetadataEntries.Models.Commands;
using ArtsakhApp.Application.People;
using ArtsakhApp.Application.People.Models.Commands.Update;
using ArtsakhApp.Application.People.Models.Responses;
using ArtsakhApp.Application.PersonRelationships.Models.Commands;
using ArtsakhApp.Application.PersonRelationships.Models.Responses;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.PersonRelationships;
public class PersonRelationshipService(
    IApplicationDbContext context,
    IPersonService personService,
    ICurrentUserService currentUserService) : IPersonRelationshipService
{
    private Guid CurrentPersonId => currentUserService.PersonId ?? throw new NotFoundException(nameof(Person));

    public async Task<Result> AttachFamilyMemberAsync(AttachFamilyMemberRequest request, CancellationToken cancellationToken)
    {
        var personExists = await context.People
            .AnyAsync(p => p.Id == request.PersonId, cancellationToken);

        if (!personExists)
        {
            throw new NotFoundException(nameof(Person), request.PersonId);
        }

        var alreadyAttached = await context.PersonRelationships
           .AnyAsync(r =>
               r.FromPersonId == CurrentPersonId &&
               r.ToPersonId == request.PersonId,
               cancellationToken);

        if (alreadyAttached)
            return AppErrors.PersonRelationshipErrors.AlreadyAttached;

        var relationship = CreatePersonRelationship(request.PersonId, request.RelationshipType, request.Language);
        context.PersonRelationships.Add(relationship);
        await context.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    public async Task<Result> AddFamilyMemberAsync(
        AddFamilyMemberCommand request,
        List<CreateFileMetadataCommand> createFileRequests,
        CancellationToken cancellationToken)
    {
        var personRequest = request.Person;

        var familyMemberId = await personService.CreatePersonAsync(personRequest, createFileRequests, cancellationToken);

        var relationship = CreatePersonRelationship(familyMemberId, request.RelationshipType, request.Person.Language);
        context.PersonRelationships.Add(relationship);

        await context.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    public async Task<Result> UpdateFamilyMemberAsync(
        UpdateFamilyMemberCommand request,
        List<Guid> deletedFileRequets,
        List<CreateFileMetadataCommand> createFileRequests,
        CancellationToken cancellationToken)
    {
        var relationship = await context.PersonRelationships
            .FirstOrDefaultAsync(r => r.FromPersonId == CurrentPersonId && r.ToPersonId == request.ToPersonId, cancellationToken) 
            ?? throw new NotFoundException(nameof(PersonRelationship), request.ToPersonId);

        var personUpdateRequest = new UpdatePersonCommand
        {
            Id = request.ToPersonId,
            PersonDetailsRequest = request.PersonRequest,
            DeletedFileMetadataIds = deletedFileRequets,
            CreateFileMetadataRequests = createFileRequests,
        };

        await personService.UpdatePersonAsync(personUpdateRequest, cancellationToken);

        relationship.RelationshipType = request.RelationshipType;
        relationship.Language = request.PersonRequest.Language;

        await context.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    public async Task<List<MiniPersonInfoResponse>> GetFamilyMembersAsync(CancellationToken cancellationToken)
    {
        var familyMembers = await context.PersonRelationships
            .AsNoTracking()
            .Where(r => r.FromPersonId == CurrentPersonId && r.ToPerson != null)
            .Select(r => new
            {
                r.RelationshipType,
                Person = r.ToPerson,
                Language = r.Language.ToString(),
                IsCreatedByCurrentUser = r.ToPerson.CreatedBy == currentUserService.Id,
                IsRegisteredUser = context.Users.Any(u => u.PersonId == r.ToPersonId)
            })
            .Select(x => new MiniPersonInfoResponse
            {
                Id = x.Person.Id,
                Firstname = x.Person.PersonTranslations
                    .Where(t => t.Language == x.Language)
                    .Select(t => t.Firstname)
                    .FirstOrDefault()
                    ?? x.Person.PersonTranslations.Select(t => t.Firstname).FirstOrDefault()
                    ?? string.Empty,

                Lastname = x.Person.PersonTranslations
                    .Where(t => t.Language == x.Language)
                    .Select(t => t.Lastname)
                    .FirstOrDefault()
                    ?? x.Person.PersonTranslations.Select(t => t.Lastname).FirstOrDefault()
                    ?? string.Empty,

                Birthdate = x.Person.Birthdate,
                RelationshipType = x.RelationshipType,
                IsEditable = x.IsCreatedByCurrentUser && !x.IsRegisteredUser
            })
            .ToListAsync(cancellationToken);

        return familyMembers;
    }

    private PersonRelationship CreatePersonRelationship(Guid toPersonId, RelationshipType relationshipType, Language language)
    {
        return new PersonRelationship
        {
            FromPersonId = CurrentPersonId,
            ToPersonId = toPersonId,
            RelationshipType = relationshipType,
            Language = language,
        };
    }

    public async Task<FamilyMemberDetailResponse> GetFamilyMemberDetailByIdAsync(
        Guid toPersonId,
        Language? lang,
        CancellationToken cancellationToken)
    {
        var relationship = await context.PersonRelationships
            .AsNoTracking()
            .Where(r => r.FromPersonId == CurrentPersonId && r.ToPersonId == toPersonId)
            .Select(r => new
            {
                r.RelationshipType,
                r.Language
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (relationship == null)
        {
            throw new NotFoundException(nameof(PersonRelationship), toPersonId);
        }

        var baseDetails = await personService.GetPersonDetailBaseByIdAsync(toPersonId, lang ?? relationship.Language, cancellationToken);

        return new FamilyMemberDetailResponse(baseDetails, relationship.RelationshipType);
    }

    public async Task<Result> UpdateRelationshipTypeAsync(
        UpdateRelationshipTypeCommand request,
        CancellationToken cancellationToken)
    {
        var relationship = await context.PersonRelationships
            .FirstOrDefaultAsync(r => r.FromPersonId == CurrentPersonId && r.ToPersonId == request.ToPersonId, cancellationToken)
            ?? throw new NotFoundException(nameof(PersonRelationship), request.ToPersonId);

        relationship.RelationshipType = request.RelationshipType;

        await context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}

