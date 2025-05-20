using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.Common.Exceptions;
using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.FileMetadataEntries.Models;
using ArtsakhApp.Application.People;
using ArtsakhApp.Application.People.Responses;
using ArtsakhApp.Application.PersonRelationships.Models;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.PersonRelationships;
public class PersonRelationshipService(
    IApplicationDbContext context,
    IPersonService personService,
    ICurrentUserService currentUserService) : IPersonRelationshipService
{
    private Guid CurrentUserId => Guid.Parse(currentUserService.Id ?? throw new NotFoundException("CurrentUser is null."));

    public async Task<Result> AttachFamilyMemberAsync(AttachFamilyMemberRequest request, CancellationToken cancellationToken)
    {
        var personExists = await context.People
            .AnyAsync(p => p.Id == request.PersonId, cancellationToken);

        if (!personExists)
        {
            throw new NotFoundException($"Person with ID {request.PersonId} not found.");
        }

        var relationship = CreatePersonRelationship(request.PersonId, request.RelationshipType, null);
        context.PersonRelationships.Add(relationship);
        await context.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    public async Task<Result> AddFamilyMemberAsync(AddFamilyMemberRequest request, List<CreateFileMetadataRequest> createFileRequests, CancellationToken cancellationToken)
    {
        if (request.Person == null)
        {
            throw new ArgumentNullException(nameof(request.Person), "Person information cannot be null.");
        }

        await context.BeginTransactionAsync();

        var personRequest = request.Person;
        Guid familyMemberId = await personService.CreatePersonAsync(personRequest, createFileRequests, cancellationToken);

        var relationship = CreatePersonRelationship(familyMemberId, request.RelationshipType, request.Person.Language);
        context.PersonRelationships.Add(relationship);
        await context.CommitTransactionAsync();

        return Result.Success();
    }

    public async Task<List<MiniPersonInfoResponse>> GetFamilyMembersAsync(CancellationToken cancellationToken)
    {
        var langCode = LanguageHelper.ToCode(Language.Hy);

        var familyMembers = await context.PersonRelationships
            .Where(r => r.FromPersonId == CurrentUserId)
            .Select(r => r.ToPerson)
            .Where(p => p != null)
            .Select(p => new MiniPersonInfoResponse
            {
                Id = p.Id,
                Firstname = p.Firstname.ContainsKey(langCode) ? p.Firstname[langCode] : p.Firstname.Values.FirstOrDefault() ?? string.Empty,
                Lastname = p.Lastname.ContainsKey(langCode) ? p.Lastname[langCode] : p.Lastname.Values.FirstOrDefault() ?? string.Empty,
                Birthdate = p.Birthdate
            })
            .ToListAsync(cancellationToken);

        return familyMembers;
    }

    private PersonRelationship CreatePersonRelationship(Guid toPersonId, RelationshipType relationshipType, Language? language)
    {
        return new PersonRelationship
        {
            FromPersonId = CurrentUserId,
            ToPersonId = toPersonId,
            RelationshipType = relationshipType,
            Language = language ?? Language.En,
        };
    }
}
