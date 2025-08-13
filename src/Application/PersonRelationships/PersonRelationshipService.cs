using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.FileMetadataEntries.Models.Commands;
using ArtsakhApp.Application.People;
using ArtsakhApp.Application.People.Models.Commands.Update;
using ArtsakhApp.Application.PersonRelationships.Models.Commands;
using ArtsakhApp.Application.PersonRelationships.Models.Queries;
using ArtsakhApp.Application.PersonRelationships.Models.Responses;
using ArtsakhApp.Application.PersonRelationships.Models.Responses.Base;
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
        await EnsureCurrentPersonIsApprovedAsync(cancellationToken);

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
        await EnsureCurrentPersonIsApprovedAsync(cancellationToken);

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
        await EnsureCurrentPersonIsApprovedAsync(cancellationToken);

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

    public async Task<List<FamilyMemberResponse>> GetFamilyMembersAsync(CancellationToken cancellationToken)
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
            .Select(x => new FamilyMemberResponse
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
        await EnsureCurrentPersonIsApprovedAsync(cancellationToken);

        var relationship = await context.PersonRelationships
            .FirstOrDefaultAsync(r => r.FromPersonId == CurrentPersonId && r.ToPersonId == request.ToPersonId, cancellationToken)
            ?? throw new NotFoundException(nameof(PersonRelationship), request.ToPersonId);

        relationship.RelationshipType = request.RelationshipType;

        await context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<PaginatedList<FamilyHeadResponse>> GetFamilyHeadsAsync(
        GetFamilyHeadsByFilterQuery query, 
        CancellationToken cancellationToken)
    {
        var langCode = query.Language.ToCode();

        var peopleQueryable =
             from person in context.People
             join user in context.Users on person.Id equals user.PersonId into personUsers
             from user in personUsers.DefaultIfEmpty()
             where context.PersonRelationships
                 .Any(r => r.FromPersonId == person.Id)
             select new { person, user };

        peopleQueryable = peopleQueryable.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.PhoneNumber))
            peopleQueryable = peopleQueryable
                .Where(p => p.user != null && p.user.UserName!.Contains(query.PhoneNumber));

        if (!string.IsNullOrWhiteSpace(query.Email))
            peopleQueryable = peopleQueryable
                .Where(p => p.user != null && p.user.Email!.Contains(query.Email));

        if (!string.IsNullOrWhiteSpace(query.SocialCard))
            peopleQueryable = peopleQueryable
                .Where(p => p.person.SocialCard.Contains(query.SocialCard));

        if (query.IdentityDocumentType.HasValue)
            peopleQueryable = peopleQueryable
                .Where(p => p.person.IdentityDocumentType == query.IdentityDocumentType);

        if (!string.IsNullOrWhiteSpace(query.IdentityDocumentNumber))
            peopleQueryable = peopleQueryable
                .Where(p => p.person.IdentityDocumentNumber!.Contains(query.IdentityDocumentNumber));

        if (DateTime.TryParse(query.BirthdateStart, out var startDate))
            peopleQueryable = peopleQueryable
                .Where(p => p.person.Birthdate >= startDate.Date);

        if (DateTime.TryParse(query.BirthdateEnd, out var endDate))
            peopleQueryable = peopleQueryable
                .Where(p => p.person.Birthdate <= endDate.Date);

        if (query.RepublicId.HasValue)
            peopleQueryable = peopleQueryable
                .Where(p => p.person.RegistrationAddress.RepublicId == query.RepublicId);

        if (query.ProvinceId.HasValue)
            peopleQueryable = peopleQueryable
                .Where(p => p.person.RegistrationAddress.ProvinceId == query.ProvinceId);

        if (query.CommunityId.HasValue)
            peopleQueryable = peopleQueryable
                .Where(p => p.person.RegistrationAddress.CommunityId == query.CommunityId);

        if (!string.IsNullOrWhiteSpace(query.StreetAndNumber))
            peopleQueryable = peopleQueryable
                .Where(p => p.person.RegistrationAddress.StreetAndNumber.Contains(query.StreetAndNumber));

        if (!string.IsNullOrWhiteSpace(query.Firstname))
        {
            var lower = query.Firstname.Trim().ToLower();
            peopleQueryable = peopleQueryable
                .Where(p => p.person.PersonTranslations
                    .Any(t => t.Firstname.Trim().ToLower().Contains(lower)));
        }

        if (!string.IsNullOrWhiteSpace(query.Lastname))
        {
            var lower = query.Lastname.Trim().ToLower();
            peopleQueryable = peopleQueryable
                .Where(p => p.person.PersonTranslations
                    .Any(t => t.Lastname.Trim().ToLower().Contains(lower)));
        }

        if (!string.IsNullOrWhiteSpace(query.Middlename))
        {
            var lower = query.Middlename.Trim().ToLower();
            peopleQueryable = peopleQueryable
                .Where(p => p.person.PersonTranslations
                    .Any(t => t.Middlename.Trim().ToLower().Contains(lower)));
        }

        var projectedQuery = peopleQueryable
            .Select(p => new
            {
                PersonId = p.person.Id,
                PhoneNumber = p.user != null ? p.user.UserName : null,
                Email = p.user != null ? p.user.Email : null,
                p.person.SocialCard,
                p.person.IdentityDocumentType,
                p.person.IdentityDocumentNumber,
                p.person.Birthdate,
                PersonTranslations = p.person.PersonTranslations.ToList(),
                RegistrationAddress = new
                {
                    RepublicName = p.person.RegistrationAddress!.Republic != null
                        ? p.person.RegistrationAddress.Republic.RepublicContents
                            .Where(rc => rc.Language == query.Language)
                            .Select(rc => rc.Name)
                            .FirstOrDefault()
                        : null,
                    ProvinceName = p.person.RegistrationAddress.Province != null
                        ? p.person.RegistrationAddress.Province.ProvinceContents
                            .Where(pc => pc.Language == query.Language)
                            .Select(pc => pc.Name)
                            .FirstOrDefault()
                        : null,
                    CommunityName = p.person.RegistrationAddress.Community != null
                        ? p.person.RegistrationAddress.Community.CommunityContents
                            .Where(cc => cc.Language == query.Language)
                            .Select(cc => cc.Name)
                            .FirstOrDefault()
                        : null,
                    p.person.RegistrationAddress.StreetAndNumber
                },
                CreatedAt = p.person.Created,
            });

        var people = await projectedQuery
            .OrderByDescending(p => p.CreatedAt)
            .PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);

        var familyHeads = people.Items.Select(p =>
        {
            var firstName = TranslationHelper.GetLocalizedValue(p.PersonTranslations, langCode, t => t.Firstname);
            var lastName = TranslationHelper.GetLocalizedValue(p.PersonTranslations, langCode, t => t.Lastname);
            var middleName = TranslationHelper.GetLocalizedValue(p.PersonTranslations, langCode, t => t.Middlename);
            var fullName = $"{lastName} {firstName} {middleName}".Trim();

            return new FamilyHeadResponse
            {
                PersonId = p.PersonId,
                FullName = fullName,
                PhoneNumber = p.PhoneNumber,
                Email = p.Email,
                SocialCard = p.SocialCard,
                IdentityDocumentType = p.IdentityDocumentType,
                IdentityDocumentNumber = p.IdentityDocumentNumber,
                Birthdate = p.Birthdate,
                RegistrationAddressResponse = new AddressResponse
                {
                    RepublicName = p.RegistrationAddress.RepublicName ?? "",
                    ProvinceName = p.RegistrationAddress.ProvinceName ?? "",
                    CommunityName = p.RegistrationAddress.CommunityName ?? "",
                    StreetAndNumber = p.RegistrationAddress.StreetAndNumber
                },
            };
        }).ToList();

        return new PaginatedList<FamilyHeadResponse>(
            familyHeads,
            people.TotalCount,
            query.PageNumber,
            query.PageSize
        );
    }

    public async Task<FamilyPageResponse> GetFamilyPageAsync(Guid? id, CancellationToken cancellationToken)
    {
        var personId = id ?? CurrentPersonId;

        var head = await context.People
            .AsNoTracking()
            .Where(p => p.Id == personId)
            .Select(p => new
            {
                p.Id,
                p.Birthdate,
                Translations = p.PersonTranslations
            })
            .FirstOrDefaultAsync(cancellationToken) 
            ?? throw new NotFoundException(nameof(Person), personId);

        var familyMembers = await context.PersonRelationships
             .AsNoTracking()
             .Where(r => r.FromPersonId == personId && r.ToPerson != null)
             .Select(r => new
             {
                 r.RelationshipType,
                 Person = r.ToPerson,
                 Language = r.Language.ToString(),
                 IsCreatedByCurrentUser = r.ToPerson.CreatedBy == currentUserService.Id,
                 IsRegisteredUser = context.Users.Any(u => u.PersonId == r.ToPersonId)
             })
             .Select(x => new FamilyMemberResponse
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

        return new FamilyPageResponse
        {
            Head = new FamilyMemberBaseResponse
            {
                Id = head.Id,
                Firstname = head.Translations.FirstOrDefault()?.Firstname ?? string.Empty,
                Lastname = head.Translations.FirstOrDefault()?.Lastname ?? string.Empty,
                Birthdate = head.Birthdate
            },
            Members = familyMembers
        };
    }

    private async Task EnsureCurrentPersonIsApprovedAsync(CancellationToken cancellationToken)
    {
        var status = await context.People
            .Where(p => p.Id == CurrentPersonId)
            .Select(p => p.VerificationStatus)
            .FirstOrDefaultAsync(cancellationToken);

        if (status != VerificationStatus.Approved)
        {
            throw new RestApiResponseException("Your profile must be approved before managing family members.");
        }
    }
}

