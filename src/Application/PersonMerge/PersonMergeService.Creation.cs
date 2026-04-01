using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Extensions;
using ArtsakhApp.Application.PersonMerge.Models.Commands;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.PersonMerge;

public partial class PersonMergeService
{
    public async Task<Guid> SelfMergeAsync(string socialCard, Guid? personId, CancellationToken cancellationToken)
    {
        var existingPerson = await context.People
            .AsNoTracking()
            .Include(p => p.User)
            .FirstOrDefaultAsync(p => p.SocialCard == socialCard && p.MergedToPersonId == null, cancellationToken)
            ?? throw new NotFoundException(nameof(Person), socialCard);

        if (existingPerson.User != null)
            throw new InvalidOperationException("EXISTING_PERSON_ALREADY_HAS_USER");

        if (existingPerson.IsLocalCitizen != true)
            throw new InvalidOperationException("CANNOT_MERGE_NON_CITIZENS");

        var currentPersonId = (currentUserService.IsEmployee() && personId != null)
            ? personId
            : currentUserService.PersonId;

        if (currentPersonId == null)
            throw new InvalidOperationException("CURRENT_USER_HAS_NO_PERSON");

        var mergeCommand = new MergePeopleCommand
        {
            FirstPersonId = currentPersonId.Value,
            SecondPersonId = existingPerson.Id
        };

        return await MergePeopleAsync(mergeCommand, isSelfMerge: true, cancellationToken);
    }

    public async Task<Guid> MergePeopleAsync(MergePeopleCommand request, bool isSelfMerge = false, CancellationToken cancellationToken = default)
    {
        try
        {
            await context.BeginTransactionAsync();

            var people = await context.People
                .Include(p => p.User)
                .Include(p => p.PersonTranslations)
                .Include(p => p.AssetCoOwnerships)
                .Include(p => p.RelationshipsFrom)
                .Include(p => p.RelationshipsTo)
                .AsSplitQuery()
                .Where(p => p.Id == request.FirstPersonId || p.Id == request.SecondPersonId)
                .ToListAsync(cancellationToken);

            if (people.Count != 2)
                throw new NotFoundException(nameof(Person), request.FirstPersonId + " or " + request.SecondPersonId);

            var personA = people.First(p => p.Id == request.FirstPersonId);
            var personB = people.First(p => p.Id == request.SecondPersonId);

            EnsureNotDeactivated(personA, personB);
            await EnsureNotMerged(personA, personB);

            var (retainedPerson, mergedPerson, shouldCopyData) = ChooseRetainedPerson(personA, personB);

            EnsureNoConflictRelations(retainedPerson, mergedPerson);
            await EnsureNoCoOwnershipConflictAsync(retainedPerson, mergedPerson, cancellationToken);

            MergeAssetCoOwnerships(retainedPerson, mergedPerson);
            MergeRelationships(retainedPerson, mergedPerson);
            MergeTranslations(retainedPerson, mergedPerson);

            if (shouldCopyData)
            {
                CopyPersonalData(retainedPerson, mergedPerson, isSelfMerge);
                var mergedFiles = context.PersonFiles
                   .Where(f => f.PersonId == mergedPerson.Id)
                   .ToList();

                foreach (var file in mergedFiles)
                {
                    file.PersonId = retainedPerson.Id;
                }
            }

            var mergedPersonOldCard = mergedPerson.SocialCard;
            var retainedPersonOldCard = retainedPerson.SocialCard;

            await HandleLocalCitizenSocialCards(retainedPerson, mergedPerson, cancellationToken);

            HandleUserAccount(retainedPerson, mergedPerson);

            mergedPerson.MergedToPersonId = retainedPerson.Id;

            var previouslyMergedPeople = await context.People
                .Where(p => p.MergedToPersonId == mergedPerson.Id)
                .ToListAsync(cancellationToken);

            foreach (var prev in previouslyMergedPeople)
            {
                prev.MergedToPersonId = retainedPerson.Id;
            }

            await MoveOwnedPropertiesAsync(retainedPerson, mergedPerson, cancellationToken);

            await CreateAsync(mergedPerson.Id, retainedPerson.Id, mergedPersonOldCard, retainedPersonOldCard, cancellationToken);

            await context.SaveChangesAsync(cancellationToken);

            await LogMergeHistory(retainedPerson, mergedPerson, cancellationToken);

            await context.CommitTransactionAsync();

            return retainedPerson.Id;
        }
        catch (Exception ex)
        {
            throw new RestApiResponseException(ex.Message);
        }
    }

    private void EnsureNotDeactivated(Person a, Person b)
    {
        if ((a.User?.LockoutEnd > DateTime.UtcNow) || (b.User?.LockoutEnd > DateTime.UtcNow))
            throw new RestApiResponseException("CANNOT_MERGE_DEACTIVATED_ACCOUNTS");
    }

    private async Task EnsureNotMerged(Person a, Person b)
    {
        if (a.MergedToPersonId.HasValue || b.MergedToPersonId.HasValue)
            throw new RestApiResponseException("MERGE_CONFLICT_DETECTED");
    }

    private void EnsureNoConflictRelations(Person retained, Person merged)
    {
        if (merged.RelationshipsTo.Any(r => r.FromPersonId == retained.Id) ||
            merged.RelationshipsFrom.Any(r => r.ToPersonId == retained.Id))
            throw new RestApiResponseException("CANNOT_MERGE_RELATION_EXISTS");
    }

    private void MergeAssetCoOwnerships(Person retained, Person merged)
    {
        retained.AssetCoOwnerships ??= new List<AssetCoOwnership>();
        foreach (var co in merged.AssetCoOwnerships ?? Enumerable.Empty<AssetCoOwnership>())
        {
            bool exists = retained.AssetCoOwnerships.Any(x =>
              x.AssetId == co.AssetId &&
              x.AssetType == co.AssetType);

            if (exists)
            {
                context.AssetCoOwnerships.Remove(co);
                continue;
            }

            co.PersonId = retained.Id;
            retained.AssetCoOwnerships.Add(co);
        }
    }

    private void MergeRelationships(Person retained, Person merged)
    {
        merged.RelationshipsFrom ??= new List<PersonRelationship>();
        foreach (var rel in merged.RelationshipsFrom)
        {
            rel.FromPersonId = retained.Id;
            retained.RelationshipsFrom.Add(rel);
        }

        merged.RelationshipsTo ??= new List<PersonRelationship>();
        foreach (var rel in merged.RelationshipsTo)
        {
            bool exists = retained.RelationshipsTo.Any(r =>
                r.FromPersonId == rel.FromPersonId
            );

            if (!exists)
            {
                rel.ToPersonId = retained.Id;
                retained.RelationshipsTo.Add(rel);
            }
            else
            {
                context.PersonRelationships.Remove(rel);
            }
        }
    }

    private void MergeTranslations(Person retained, Person merged)
    {
        foreach (var t in merged.PersonTranslations)
        {
            bool exists = retained.PersonTranslations
                .Any(rt => rt.Language == t.Language);

            if (!exists)
            {
                var copy = new PersonTranslation
                {
                    PersonId = retained.Id,
                    Language = t.Language,
                    FirstName = t.FirstName,
                    LastName = t.LastName,
                    MiddleName = t.MiddleName
                };

                retained.PersonTranslations.Add(copy);
            }
        }
    }

    private async Task HandleLocalCitizenSocialCards(Person retained, Person merged, CancellationToken cancellationToken)
    {
        if (retained.IsLocalCitizen == true && merged.IsLocalCitizen == true)
        {
            merged.SocialCard = GenerateMergeSocialCard();
            merged.IsLocalCitizen = false;
            merged.IsPreverified = false;
        }
        else if (retained.IsLocalCitizen != true && merged.IsLocalCitizen == true)
        {
            var tempSocialCard = GenerateMergeSocialCard();

            var retainedSocialCard = retained.SocialCard;
            var mergedSocialCard = merged.SocialCard;

            merged.SocialCard = tempSocialCard;
            await context.SaveChangesAsync(cancellationToken);

            retained.IsLocalCitizen = true;
            retained.SocialCard = mergedSocialCard;
            retained.IsPreverified = merged.IsPreverified;

            merged.IsLocalCitizen = false;
            merged.SocialCard = retainedSocialCard;
            merged.IsPreverified = false;
        }
    }

    private void HandleUserAccount(Person retained, Person merged)
    {
        if (retained.User == null || merged.User == null) return;

        if (string.IsNullOrWhiteSpace(retained.User.Email))
            retained.User.Email = merged.User.Email;

        if (string.IsNullOrWhiteSpace(retained.User.PhoneNumber))
            retained.User.PhoneNumber = merged.User.PhoneNumber;

        merged.User.LockoutEnabled = true;
        merged.User.LockoutEnd = DateTimeOffset.MaxValue;

        merged.User.Email = null;
        merged.User.NormalizedEmail = null;
        merged.User.UserName = null;
        merged.User.NormalizedUserName = null;
        merged.User.PhoneNumber = null;
        merged.User.EmailConfirmed = false;
        merged.User.PhoneNumberConfirmed = false;
    }

    private async Task LogMergeHistory(Person retained, Person merged, CancellationToken cancellationToken)
    {
        var histories = new[]
        {
            new { EntityId = merged.Id, Comment = $"Merged into person {merged.SocialCard}" },
            new { EntityId = retained.Id, Comment = $"Received merge from person {merged.SocialCard}" }
        };

        foreach (var h in histories)
        {
            await actionHistoryService.CreateAsync(
                entityId: h.EntityId,
                entityType: EntityType.Person,
                eventType: HistoryEventType.Updated,
                targetDisplayName: h.Comment.Split(' ').Last(),
                comment: h.Comment,
                cancellationToken: cancellationToken
            );
        }
    }
    private async Task EnsureNoCoOwnershipConflictAsync(Person retained, Person merged, CancellationToken cancellationToken)
    {
        var p1 = retained.Id;
        var p2 = merged.Id;

        if (await HasConflictAsync(AssetType.Building, p1, p2, cancellationToken))
            throw new RestApiResponseException("MERGE_CONFLICT_ASSET_CO_OWNERSHIP_BUILDING");

        if (await HasConflictAsync(AssetType.Land, p1, p2, cancellationToken))
            throw new RestApiResponseException("MERGE_CONFLICT_ASSET_CO_OWNERSHIP_LAND");

        if (await HasConflictAsync(AssetType.MovableProperty, p1, p2, cancellationToken))
            throw new RestApiResponseException("MERGE_CONFLICT_ASSET_CO_OWNERSHIP_MOVABLE");

        if (await HasConflictAsync(AssetType.LegalPerson, p1, p2, cancellationToken))
            throw new RestApiResponseException("MERGE_CONFLICT_ASSET_CO_OWNERSHIP_LEGAL");
    }

    private async Task<bool> HasConflictAsync(AssetType type, Guid p1, Guid p2, CancellationToken token)
    {
        var mainOwners = type switch
        {
            AssetType.Building => await context.Buildings
                .Where(b => (b.PersonId == p1 || b.PersonId == p2 ||
                            (b.LegalPerson != null && b.LegalPerson.PersonId == p1) ||
                            (b.LegalPerson != null && b.LegalPerson.PersonId == p2)))
                .Select(b => new OwnerAssetEx(
                    b.Id,
                    b.PersonId ?? b.LegalPerson.PersonId,
                    true
                ))
                .ToListAsync(token),

            AssetType.Land => await context.Lands
                .Where(l => (l.PersonId == p1 || l.PersonId == p2 ||
                            (l.LegalPerson != null && l.LegalPerson.PersonId == p1) ||
                            (l.LegalPerson != null && l.LegalPerson.PersonId == p2)))
                .Select(l => new OwnerAssetEx(
                    l.Id,
                    l.PersonId ?? l.LegalPerson.PersonId,
                    true
                ))
                .ToListAsync(token),

            AssetType.MovableProperty => await context.MovableProperties
                .Where(m => (m.PersonId == p1 || m.PersonId == p2 ||
                            (m.LegalPerson != null && m.LegalPerson.PersonId == p1) ||
                            (m.LegalPerson != null && m.LegalPerson.PersonId == p2)))
                .Select(m => new OwnerAssetEx(
                    m.Id,
                    m.PersonId ?? m.LegalPerson.PersonId,
                    true
                ))
                .ToListAsync(token),

            AssetType.LegalPerson => await context.LegalPeople
                .Where(lp => lp.PersonId == p1 || lp.PersonId == p2)
                .Select(lp => new OwnerAssetEx(
                    lp.Id,
                    lp.PersonId,
                    true
                ))
                .ToListAsync(token),

            _ => throw new ArgumentOutOfRangeException(nameof(type))
        };

        var coOwners = await context.AssetCoOwnerships
            .Where(ac => ac.AssetType == type && (ac.PersonId == p1 || ac.PersonId == p2))
            .Select(ac => new OwnerAssetEx(ac.AssetId, ac.PersonId, false))
            .ToListAsync(token);

        var combined = mainOwners.Concat(coOwners);

        return combined
            .GroupBy(x => x.AssetId)
            .Any(g =>
            {
                bool p1Main = g.Any(x => x.OwnerId == p1 && x.IsMainOwner);
                bool p1Co = g.Any(x => x.OwnerId == p1 && !x.IsMainOwner);
                bool p2Main = g.Any(x => x.OwnerId == p2 && x.IsMainOwner);
                bool p2Co = g.Any(x => x.OwnerId == p2 && !x.IsMainOwner);

                return (p1Main && p2Co) || (p2Main && p1Co);
            });
    }

    private record OwnerAssetEx(Guid AssetId, Guid OwnerId, bool IsMainOwner);

    private static (Person Retained, Person Merged, bool CopyData) ChooseRetainedPerson(Person a, Person b)
    {
        // If both are Users
        if (a.User != null && b.User != null)
        {
            if (IsHigherVerification(a, b))
                return (a, b, false);
            return (b, a, false);
        }

        // User vs FamilyMember
        if (a.User != null && b.IsExclusiveFamilyMember())
        {
            if (a.VerificationStatus == VerificationStatus.None && b.VerificationStatus == VerificationStatus.Approved)
                return (a, b, true); // copy into user
            return (a, b, false); // otherwise keep user
        }
        if (b.User != null && a.IsExclusiveFamilyMember())
        {
            if (b.VerificationStatus == VerificationStatus.None && a.VerificationStatus == VerificationStatus.Approved)
                return (b, a, true);
            return (b, a, false);
        }

        // User vs CoOwner -> keep user, no copy
        if (a.User != null && b.IsExclusiveCoOwner()) return (a, b, false);
        if (b.User != null && a.IsExclusiveCoOwner()) return (b, a, false);

        // FamilyMember vs FamilyMember -> keep higher verification
        if (a.IsExclusiveFamilyMember() && b.IsExclusiveFamilyMember())
        {
            if (IsHigherVerification(a, b))
                return (a, b, false);
            return (b, a, false);
        }

        // FamilyMember vs CoOwner -> keep family member, no copy
        if (a.IsExclusiveFamilyMember() && b.IsExclusiveCoOwner()) return (a, b, false);
        if (b.IsExclusiveFamilyMember() && a.IsExclusiveCoOwner()) return (b, a, false);

        // CoOwner vs CoOwner -> just pick one, no copy
        if (a.IsExclusiveCoOwner() && b.IsExclusiveCoOwner()) return (a, b, false);

        // Default: retain a
        return (a, b, false);
    }

    private static bool IsHigherVerification(Person a, Person b)
    {
        if (a.VerificationStatus == VerificationStatus.Rejected) return false;
        if (b.VerificationStatus == VerificationStatus.Rejected) return true;

        if (a.VerificationStatus == b.VerificationStatus)
        {
            if (a.IsLocalCitizen == true && b.IsLocalCitizen != true)
                return true;

            if (b.IsLocalCitizen == true && a.IsLocalCitizen != true)
                return false;
            else return true;
        }

        return a.VerificationStatus > b.VerificationStatus;
    }

    private static void CopyPersonalData(Person retained, Person merged, bool isSelfMerge = false)
    {
        if (string.IsNullOrWhiteSpace(retained.IdentityDocumentNumber) &&
         !string.IsNullOrWhiteSpace(merged.IdentityDocumentNumber))
        {
            retained.IdentityDocumentNumber = merged.IdentityDocumentNumber;
            retained.IdentityDocumentType = merged.IdentityDocumentType;
            retained.DocumentIssueDate = merged.DocumentIssueDate;
            retained.DocumentExpiryDate = merged.DocumentExpiryDate;
            retained.DocumentIssuer = merged.DocumentIssuer;
        }

        if (!retained.Gender.HasValue && merged.Gender.HasValue)
            retained.Gender = merged.Gender;

        if (retained.RegistrationAddressId == null && merged.RegistrationAddressId != null)
            retained.RegistrationAddressId = merged.RegistrationAddressId;

        if (retained.ResidentialAddressId == null && merged.ResidentialAddressId != null)
            retained.ResidentialAddressId = merged.ResidentialAddressId;

        if (retained.BirthplaceId == null && merged.BirthplaceId != null)
            retained.BirthplaceId = merged.BirthplaceId;

        if (!retained.AddressMatches.HasValue && merged.AddressMatches.HasValue)
            retained.AddressMatches = merged.AddressMatches;

        if (string.IsNullOrWhiteSpace(retained.Education) && !string.IsNullOrWhiteSpace(merged.Education))
            retained.Education = merged.Education;

        if (string.IsNullOrWhiteSpace(retained.Degree) && !string.IsNullOrWhiteSpace(merged.Degree))
            retained.Degree = merged.Degree;

        if (string.IsNullOrWhiteSpace(retained.Profession) && !string.IsNullOrWhiteSpace(merged.Profession))
            retained.Profession = merged.Profession;

        if (string.IsNullOrWhiteSpace(retained.Occupation) && !string.IsNullOrWhiteSpace(merged.Occupation))
            retained.Occupation = merged.Occupation;

        if (string.IsNullOrWhiteSpace(retained.StudyInstitution) && !string.IsNullOrWhiteSpace(merged.StudyInstitution))
            retained.StudyInstitution = merged.StudyInstitution;

        if (string.IsNullOrWhiteSpace(retained.HealthCondition) && !string.IsNullOrWhiteSpace(merged.HealthCondition))
            retained.HealthCondition = merged.HealthCondition;

        if (!retained.DependentsCount.HasValue && merged.DependentsCount.HasValue)
            retained.DependentsCount = merged.DependentsCount;

        if (!retained.IsWillingToReturnToHomeland.HasValue && merged.IsWillingToReturnToHomeland.HasValue)
        {
            retained.IsWillingToReturnToHomeland = merged.IsWillingToReturnToHomeland;
            retained.ReturnToHomelandComment = merged.ReturnToHomelandComment;
        }

        if (!retained.NeedsFinancialAssistance.HasValue && merged.NeedsFinancialAssistance.HasValue)
        {
            retained.NeedsFinancialAssistance = merged.NeedsFinancialAssistance;
            retained.FinancialAssistanceNeedComment = merged.FinancialAssistanceNeedComment;
        }

        if (!retained.IsWillingToProvideFinancialAssistance.HasValue && merged.IsWillingToProvideFinancialAssistance.HasValue)
        {
            retained.IsWillingToProvideFinancialAssistance = merged.IsWillingToProvideFinancialAssistance;
            retained.FinancialAssistanceOfferComment = merged.FinancialAssistanceOfferComment;
        }

        if (!retained.HasPropertyInArtsakh.HasValue && merged.HasPropertyInArtsakh.HasValue)
            retained.HasPropertyInArtsakh = merged.HasPropertyInArtsakh;

        if (string.IsNullOrWhiteSpace(retained.FatherTribeName) && !string.IsNullOrWhiteSpace(merged.FatherTribeName))
            retained.FatherTribeName = merged.FatherTribeName;

        if (string.IsNullOrWhiteSpace(retained.MotherTribeName) && !string.IsNullOrWhiteSpace(merged.MotherTribeName))
            retained.MotherTribeName = merged.MotherTribeName;

        retained.VerificationStatus = isSelfMerge
            ? (merged.VerificationStatus == VerificationStatus.Approved
                ? VerificationStatus.Pending
                : retained.VerificationStatus)
            : merged.VerificationStatus;
    }

    public async Task CreateAsync(
        Guid mergedPersonId,
        Guid retainedPersonId,
        string? mergedPersonOldCard,
        string? retainedPersonOldCard,
        CancellationToken cancellationToken)
    {
        var history = new PersonMergeHistory
        {
            MergedPersonId = mergedPersonId,
            MergedPersonOldSocialCard = mergedPersonOldCard,
            RetainedPersonId = retainedPersonId,
            RetainedPersonOldSocialCard = retainedPersonOldCard,
            MergedAt = DateTime.UtcNow,
            MergedByUserId = currentUserService.Id!
        };

        await context.PersonMergeHistories.AddAsync(history, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }

    private async Task MoveOwnedPropertiesAsync(Person retainedPerson, Person mergedPerson, CancellationToken cancellationToken)
    {
        // Move Buildings
        var buildings = await context.Buildings
            .Where(b => b.PersonId == mergedPerson.Id)
            .ToListAsync(cancellationToken);

        foreach (var building in buildings)
            building.PersonId = retainedPerson.Id;

        // Move Lands
        var lands = await context.Lands
            .Where(l => l.PersonId == mergedPerson.Id)
            .ToListAsync(cancellationToken);

        foreach (var land in lands)
            land.PersonId = retainedPerson.Id;

        // Move Movable Properties
        var movables = await context.MovableProperties
            .Where(m => m.PersonId == mergedPerson.Id)
            .ToListAsync(cancellationToken);

        foreach (var movable in movables)
            movable.PersonId = retainedPerson.Id;

        // Move Legal Entities
        var entities = await context.LegalPeople
            .Where(e => e.PersonId == mergedPerson.Id)
            .ToListAsync(cancellationToken);

        foreach (var entity in entities)
            entity.PersonId = retainedPerson.Id;
    }

    private string GenerateMergeSocialCard()
    {
        string card;
        do
        {
            var letter = (char)('A' + Random.Shared.Next(0, 26));
            card = $"M{letter}{Guid.NewGuid().ToString("N").Substring(0, 8)}"; // M + letter + 8 chars from GUID
        }
        while (context.People.AsNoTracking().Any(p => p.SocialCard == card));

        return card;
    }
}
