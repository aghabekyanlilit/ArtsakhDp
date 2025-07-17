using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.FileMetadataEntries.Models.Commands;
using ArtsakhApp.Application.People;
using ArtsakhApp.Application.People.Models.Commands.Shared;
using ArtsakhApp.Application.People.Models.Commands.Update;
using ArtsakhApp.Application.People.Models.Responses;
using ArtsakhApp.Application.PersonRelationships.Models.Commands;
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
            throw new NotFoundException($"Person with ID {request.PersonId} not found.");
        }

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
        if (request.Person == null)
            throw new ArgumentNullException(nameof(request.Person), "Person information cannot be null.");

        var personRequest = request.Person;

        var existingPerson = await context.People
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.SocialCard == personRequest.SocialCard, cancellationToken);

        Guid familyMemberId;

        if (existingPerson == null)
        {
            familyMemberId = await personService.CreatePersonAsync(personRequest, createFileRequests, cancellationToken);
        }
        else
        {
            familyMemberId = existingPerson.Id;

            var alreadyRelated = await context.PersonRelationships
                .AnyAsync(r => r.FromPersonId == CurrentPersonId && r.ToPersonId == familyMemberId, cancellationToken);

            if (alreadyRelated)
                throw new RestApiResponseException("FAMILY_MEMBER_EXISTS");

            switch (existingPerson.VerificationStatus)
            {
                case VerificationStatus.None:
                    await personService.UpdatePersonAsync(new UpdatePersonCommand
                    {
                        Id = familyMemberId,
                        PersonDetailsRequest = personRequest,
                        CreateFileMetadataRequests = createFileRequests
                    }, cancellationToken);
                    break;

                case VerificationStatus.Pending:
                    await personService.UpdateLanguageNamesAsync(new UpdatePersonNameRequest
                    {
                        PersonId = familyMemberId,
                        Language = personRequest.Language,
                        Firstname = personRequest.Firstname,
                        Lastname = personRequest.Lastname,
                        Middlename = personRequest.Middlename
                    }, cancellationToken);
                    break;
            }
        }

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
            .FirstOrDefaultAsync(r => r.FromPersonId == CurrentPersonId && r.ToPersonId == request.ToPersonId, cancellationToken);

        if (relationship == null)
        {
            throw new NotFoundException($"Relationship with person ID {request.ToPersonId} not found.");
        }

        await context.BeginTransactionAsync();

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

        await context.CommitTransactionAsync();

        return Result.Success();
    }

    public async Task<List<MiniPersonInfoResponse>> GetFamilyMembersAsync(CancellationToken cancellationToken)
    {
        var familyMembers = await context.PersonRelationships
            .AsNoTracking()
            .Where(r => r.FromPersonId == CurrentPersonId && r.ToPerson != null)
            .Select(r => new
            {
                Person = r.ToPerson,
                Language = r.Language.ToString(),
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

                Birthdate = x.Person.Birthdate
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
}
