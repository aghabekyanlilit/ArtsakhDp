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
using ArtsakhApp.Application.People.Models.Commands.Shared;
using ArtsakhApp.Application.People.Models.Commands.Update;
using ArtsakhApp.Application.People.Models.Queries;
using ArtsakhApp.Application.PermissionChecker;
using ArtsakhApp.Application.PersonRelationships.Models.Commands;
using ArtsakhApp.Application.PersonRelationships.Models.Queries;
using ArtsakhApp.Application.PersonRelationships.Models.Responses;
using ArtsakhApp.Application.PersonRelationships.Models.Responses.Base;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.PersonRelationships;
public class PersonRelationshipService(
    IApplicationDbContext context,
    IPersonService personService,
    ICurrentUserService currentUserService,
    IPermissionCheckerService permissionCheckerService) : IPersonRelationshipService
{
    private Guid CurrentPersonId => currentUserService.PersonId ?? throw new NotFoundException(nameof(Person));

    public async Task<Result> AttachFamilyMemberAsync(AttachFamilyMemberRequest request, CancellationToken cancellationToken)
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

        var personExists = await context.People
            .AnyAsync(p => p.Id == request.PersonId, cancellationToken);

        if (!personExists)
        {
            throw new NotFoundException(nameof(Person), request.PersonId);
        }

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
            request.Person.Basic.SocialCard, 
            cancellationToken: cancellationToken);

        var personRequest = request.Person;

        var familyMemberId = await personService.CreateFamilyMemberAsync(personRequest, createFileRequests, cancellationToken);

        var relationship = CreatePersonRelationship(
            ownerPersonId,
            familyMemberId, 
            request.RelationshipType, 
            request.Person.Basic.Name.Language);

        context.PersonRelationships.Add(relationship);

        await context.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    public async Task<Result> UpdateFamilyMemberAsync(
        UpdateFamilyMemberCommand request,
        List<CreateFileMetadataCommand> createFileRequests,
        CancellationToken cancellationToken)
    {
        if (currentUserService.IsInRole(Roles.Customer)) {
            await ValidateOwnerPersonForFamilyMemberAsync(request.PersonRequest.Basic.SocialCard, cancellationToken: cancellationToken);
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

        await personService.UpdatePersonAsync(updateRequest, cancellationToken);

        relationship.RelationshipType = request.RelationshipType;
        relationship.Language = request.PersonRequest.Basic.Name.Language;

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
                FirstName = x.Person.PersonTranslations
                    .Where(t => t.Language == x.Language)
                    .Select(t => t.FirstName)
                    .FirstOrDefault()
                    ?? x.Person.PersonTranslations.Select(t => t.FirstName).FirstOrDefault()
                    ?? string.Empty,

                LastName = x.Person.PersonTranslations
                    .Where(t => t.Language == x.Language)
                    .Select(t => t.LastName)
                    .FirstOrDefault()
                    ?? x.Person.PersonTranslations.Select(t => t.LastName).FirstOrDefault()
                    ?? string.Empty,

                Birthdate = x.Person.Birthdate,
                RelationshipType = x.RelationshipType,
                IsEditable = x.IsCreatedByCurrentUser && !x.IsRegisteredUser
            })
            .ToListAsync(cancellationToken);

        return familyMembers;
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

    public async Task<FamilyMemberDetailResponse> GetFamilyMemberDetailByIdAsync(
        GetFamilyMemberDetailByIdQuery request,
        CancellationToken cancellationToken)
    {
        var fromPersonId = request.FromPersonId ?? CurrentPersonId; 

        var relationship = await context.PersonRelationships
            .AsNoTracking()
            .Where(r => r.FromPersonId == fromPersonId && r.ToPersonId == request.ToPersonId)
            .Select(r => new
            {
                r.RelationshipType,
                r.Language
            })
            .FirstOrDefaultAsync(cancellationToken) 
            ?? throw new NotFoundException(nameof(PersonRelationship), request.ToPersonId);

        var baseDetails = await personService.GetPersonFormDataByIdAsync(new GetPersonDetailBaseByIdQuery
        {
            PersonId = request.ToPersonId,
            Language = relationship.Language
        }, cancellationToken);

        return new FamilyMemberDetailResponse(baseDetails, relationship.RelationshipType);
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
        return Result.Success();
    }

    public async Task<PaginatedList<FamilyHeadResponse>> GetFamilyHeadsAsync(
        GetFamilyHeadsByFilterQuery query, 
        CancellationToken cancellationToken)
    {
        var langCode = query.Language.ToCode();

        var peopleQueryable = context.People
            .AsNoTracking()
            .Where(p => p.User != null)
            .Include(p => p.User)
            .Include(p => p.PersonTranslations)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.PhoneNumber))
            peopleQueryable = peopleQueryable
                .Where(p => p.User != null && p.User.UserName!.Contains(query.PhoneNumber));

        if (!string.IsNullOrWhiteSpace(query.Email))
            peopleQueryable = peopleQueryable
                .Where(p => p.User != null && p.User.Email!.Contains(query.Email));

        if (!string.IsNullOrWhiteSpace(query.SocialCard))
            peopleQueryable = peopleQueryable
                .Where(p => p.SocialCard.Contains(query.SocialCard));

        if (query.IdentityDocumentType.HasValue)
            peopleQueryable = peopleQueryable
                .Where(p => p.IdentityDocumentType == query.IdentityDocumentType);

        if (!string.IsNullOrWhiteSpace(query.IdentityDocumentNumber))
            peopleQueryable = peopleQueryable
                .Where(p => p.IdentityDocumentNumber!.Contains(query.IdentityDocumentNumber));

        if (DateTime.TryParse(query.BirthdateStart, out var startDate))
            peopleQueryable = peopleQueryable
                .Where(p => p.Birthdate >= startDate.Date);

        if (DateTime.TryParse(query.BirthdateEnd, out var endDate))
            peopleQueryable = peopleQueryable
                .Where(p => p.Birthdate <= endDate.Date);

        if (query.RepublicId.HasValue)
            peopleQueryable = peopleQueryable
                .Where(p => p.RegistrationAddress.RepublicId == query.RepublicId);

        if (query.ProvinceId.HasValue)
            peopleQueryable = peopleQueryable
                .Where(p => p.RegistrationAddress.ProvinceId == query.ProvinceId);

        if (query.CommunityId.HasValue)
            peopleQueryable = peopleQueryable
                .Where(p => p.RegistrationAddress.CommunityId == query.CommunityId);

        if (!string.IsNullOrWhiteSpace(query.StreetAndNumber))
            peopleQueryable = peopleQueryable
                .Where(p => p.RegistrationAddress.StreetAndNumber.Contains(query.StreetAndNumber));

        if (!string.IsNullOrWhiteSpace(query.FirstName))
        {
            var lower = query.FirstName.Trim().ToLower();
            peopleQueryable = peopleQueryable
                .Where(p => p.PersonTranslations
                    .Any(t => t.FirstName.Trim().ToLower().Contains(lower)));
        }

        if (!string.IsNullOrWhiteSpace(query.LastName))
        {
            var lower = query.LastName.Trim().ToLower();
            peopleQueryable = peopleQueryable
                .Where(p => p.PersonTranslations
                    .Any(t => t.LastName.Trim().ToLower().Contains(lower)));
        }

        if (!string.IsNullOrWhiteSpace(query.MiddleName))
        {
            var lower = query.MiddleName.Trim().ToLower();
            peopleQueryable = peopleQueryable
                .Where(p => p.PersonTranslations
                    .Any(t => t.MiddleName.Trim().ToLower().Contains(lower)));
        }

        var projectedQuery = peopleQueryable
            .Select(p => new
            {
                PersonId = p.Id,
                PhoneNumber = p.User != null ? p.User.UserName : null,
                Email = p.User != null ? p.User.Email : null,
                p.SocialCard,
                p.IdentityDocumentType,
                p.IdentityDocumentNumber,
                p.Birthdate,
                PersonTranslations = p.PersonTranslations.ToList(),
                p.VerificationStatus,
                RegistrationAddress = new
                {
                    RepublicName = p.RegistrationAddress!.Republic != null
                        ? p.RegistrationAddress.Republic.RepublicContents
                            .Where(rc => rc.Language == query.Language)
                            .Select(rc => rc.Name)
                            .FirstOrDefault()
                        : null,
                    ProvinceName = p.RegistrationAddress.Province != null
                        ? p.RegistrationAddress.Province.ProvinceContents
                            .Where(pc => pc.Language == query.Language)
                            .Select(pc => pc.Name)
                            .FirstOrDefault()
                        : null,
                    CommunityName = p.RegistrationAddress.Community != null
                        ? p.RegistrationAddress.Community.CommunityContents
                            .Where(cc => cc.Language == query.Language)
                            .Select(cc => cc.Name)
                            .FirstOrDefault()
                        : null,
                    p.RegistrationAddress.StreetAndNumber
                },
                CreatedAt = p.Created,
                FamilyMembersCount = p.RelationshipsFrom.Count(),
            });

        var people = await projectedQuery
            .OrderByDescending(p => p.CreatedAt)
            .PaginatedListAsync(query.PageNumber, query.PageSize, cancellationToken);

        var familyHeads = people.Items.Select(p =>
        {
            var firstName = TranslationHelper.GetLocalizedValue(p.PersonTranslations, langCode, t => t.FirstName);
            var lastName = TranslationHelper.GetLocalizedValue(p.PersonTranslations, langCode, t => t.LastName);
            var middleName = TranslationHelper.GetLocalizedValue(p.PersonTranslations, langCode, t => t.MiddleName);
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
                VerificationStatus = p.VerificationStatus,
                RegistrationAddressResponse = new AddressResponse
                {
                    RepublicName = p.RegistrationAddress.RepublicName ?? "",
                    ProvinceName = p.RegistrationAddress.ProvinceName ?? "",
                    CommunityName = p.RegistrationAddress.CommunityName ?? "",
                    StreetAndNumber = p.RegistrationAddress.StreetAndNumber
                },
                FamilyMembersCount = p.FamilyMembersCount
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
        var isOwnFamilyPage = id == null;
        bool hasEditPermission = false;
        if (!isOwnFamilyPage)
        {
            hasEditPermission = await permissionCheckerService.HasPermissionAsync(
                InformationType.Person,
                ActionType.Edit,
                cancellationToken);
        }

        var head = await context.People
            .AsNoTracking()
            .Where(p => p.Id == personId)
            .Select(p => new
            {
                p.Id,
                p.Birthdate,
                p.VerificationStatus,
                PreferredLanguage = p.User != null ? p.User.PreferredLanguage.ToString().ToLower() : null,
                Translations = p.PersonTranslations
            })
            .FirstOrDefaultAsync(cancellationToken) 
            ?? throw new NotFoundException(nameof(Person), personId);

        bool canEditOwnMembers = isOwnFamilyPage && head.VerificationStatus == VerificationStatus.Approved;

        var familyMembers = await context.PersonRelationships
             .AsNoTracking()
             .Where(r => r.FromPersonId == personId && r.ToPerson != null)
             .Select(r => new
             {
                 r.Id,
                 r.RelationshipType,
                 Person = r.ToPerson,
                 Language = r.Language.ToString().ToLower(),
                 IsCreatedByCurrentUser = r.ToPerson.CreatedBy == currentUserService.Id,
                 IsRegisteredUser = context.Users.Any(u => u.PersonId == r.ToPersonId)
             })
             .OrderByDescending(x => x.Person.Created)
             .Select(x => new
             {
                 x.Id,
                 x.RelationshipType,
                 x.Person,
                 x.Language,
                 x.IsRegisteredUser,
                 NotEditableReason = canEditOwnMembers
                ? (
                    x.IsRegisteredUser
                        ? NotEditableReason.AlreadyRegistered
                        : x.Person.VerificationStatus == VerificationStatus.InProgress
                            ? NotEditableReason.VerificationInProgress
                            : x.Person.VerificationStatus == VerificationStatus.UnderReview
                                ? NotEditableReason.VerificationUnderReview
                                : !x.IsCreatedByCurrentUser
                                    ? NotEditableReason.NotCreatedByCurrentUser
                                    : NotEditableReason.None
                  )
                : (hasEditPermission
                    ? NotEditableReason.None
                    : NotEditableReason.PermissionDenied)
             })
            .Select(x => new FamilyMemberResponse
            {
                Id = x.Person.Id,
                FirstName = x.Person.PersonTranslations
                    .Where(t => t.Language == x.Language)
                    .Select(t => t.FirstName)
                    .FirstOrDefault()
                    ?? x.Person.PersonTranslations.Select(t => t.FirstName).FirstOrDefault()
                    ?? string.Empty,

                LastName = x.Person.PersonTranslations
                    .Where(t => t.Language == x.Language)
                    .Select(t => t.LastName)
                    .FirstOrDefault()
                    ?? x.Person.PersonTranslations.Select(t => t.LastName).FirstOrDefault()
                    ?? string.Empty,
                Birthdate = x.Person.Birthdate,
                VerificationStatus = x.Person.VerificationStatus,
                PersonRelationshipId = x.Id,
                RelationshipType = x.RelationshipType,
                NotEditableReason = x.NotEditableReason,
                IsEditable = x.NotEditableReason == NotEditableReason.None,
                IsRegisteredUser = x.IsRegisteredUser
            })
            .ToListAsync(cancellationToken);

        var translation = head.Translations
            .FirstOrDefault(t => t.Language.ToString().ToLower() == head.PreferredLanguage);

        return new FamilyPageResponse
        {
            Head = new FamilyMemberBaseResponse
            {
                Id = head.Id,
                FirstName = translation?.FirstName ?? string.Empty,
                LastName = translation?.LastName ?? string.Empty,
                Birthdate = head.Birthdate,
                VerificationStatus = head.VerificationStatus
            },
            Members = familyMembers
        };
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

        context.PersonRelationships.Remove(relationship);
        await context.SaveChangesAsync(cancellationToken);
    }
}

