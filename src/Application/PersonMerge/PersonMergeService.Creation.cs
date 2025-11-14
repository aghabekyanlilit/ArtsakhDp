using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Extensions;
using ArtsakhApp.Application.PersonMerge.Models.Commands;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.PersonMerge;
public partial class PersonMergeService 
{
    public async Task<Guid> MergePeopleAsync(MergePeopleCommand request, CancellationToken cancellationToken)
    {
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
        EnsureNotMerged(personA, personB);

        var (retainedPerson, mergedPerson, shouldCopyData) = ChooseRetainedPerson(personA, personB);

        EnsureNoConflictRelations(retainedPerson, mergedPerson);
        await EnsureNoCoOwnershipConflictAsync(retainedPerson, mergedPerson, cancellationToken);

        MergeAssetCoOwnerships(retainedPerson, mergedPerson);
        MergeRelationships(retainedPerson, mergedPerson);
        MergeTranslations(retainedPerson, mergedPerson);

        if (shouldCopyData)
            CopyPersonalData(retainedPerson, mergedPerson);

        HandleLocalCitizenSocialCards(retainedPerson, mergedPerson);

        HandleUserAccount(retainedPerson, mergedPerson);

        mergedPerson.MergedToPersonId = retainedPerson.Id;

        await MoveOwnedPropertiesAsync(retainedPerson, mergedPerson, cancellationToken);

        await CreateAsync(mergedPerson.Id, retainedPerson.Id, cancellationToken);

        await context.SaveChangesAsync(cancellationToken);

        await LogMergeHistory(retainedPerson, mergedPerson, cancellationToken);

        return retainedPerson.Id;
    }

    private void EnsureNotDeactivated(Person a, Person b)
    {
        if ((a.User?.LockoutEnd > DateTime.UtcNow) || (b.User?.LockoutEnd > DateTime.UtcNow))
            throw new RestApiResponseException("CANNOT_MERGE_DEACTIVATED_ACCOUNTS");
    }

    private async void EnsureNotMerged(Person a, Person b)
    {
        if (a.MergedToPersonId.HasValue || b.MergedToPersonId.HasValue ||
            await context.People.AnyAsync(p => p.MergedToPersonId == a.Id || p.MergedToPersonId == b.Id))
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
            rel.ToPersonId = retained.Id;
            retained.RelationshipsTo.Add(rel);
        }
    }

    private void MergeTranslations(Person retained, Person merged)
    {
        foreach (var t in merged.PersonTranslations)
        {
            if (!retained.PersonTranslations.Any(rt => rt.Language == t.Language))
                retained.PersonTranslations.Add(t);
        }
    }

    private void HandleLocalCitizenSocialCards(Person retained, Person merged)
    {
        if (retained.IsLocalCitizen && merged.IsLocalCitizen)
        {
            merged.SocialCard = GenerateUniqueSocialCard();
            merged.IsLocalCitizen = false;
            merged.IsPreverified = false;
        }
        else if (!retained.IsLocalCitizen && merged.IsLocalCitizen)
        {
            var tempSocialCard = GenerateUniqueSocialCard();

            var retainedSocialCard = retained.SocialCard;
            var mergedSocialCard = merged.SocialCard;

            merged.SocialCard = tempSocialCard;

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
                eventType: HistoryEventType.Update,
                targetDisplayName: h.Comment.Split(' ').Last(),
                comment: h.Comment,
                cancellationToken: cancellationToken
            );
        }
    }

    private async Task EnsureNoCoOwnershipConflictAsync(Person retained, Person merged, CancellationToken cancellationToken)
    {
        var assetChecks = new (AssetType type, IQueryable<Guid> dbSet, string errorCode)[]
        {
        (AssetType.Building, context.Buildings.Where(b => b.PersonId == retained.Id || b.LegalPerson.PersonId == retained.Id).Select(b => b.Id), "MERGE_CONFLICT_ASSET_CO_OWNERSHIP_BUILDING"),
        (AssetType.Land, context.Lands.Where(l => l.PersonId == retained.Id || l.LegalPerson.PersonId == retained.Id).Select(l => l.Id), "MERGE_CONFLICT_ASSET_CO_OWNERSHIP_LAND"),
        (AssetType.MovableProperty, context.MovableProperties.Where(m => m.PersonId == retained.Id || m.LegalPerson.PersonId == retained.Id).Select(m => m.Id), "MERGE_CONFLICT_ASSET_CO_OWNERSHIP_MOVABLE"),
        (AssetType.LegalPerson, context.LegalPeople.Where(e => e.PersonId == retained.Id).Select(e => e.Id), "MERGE_CONFLICT_ASSET_CO_OWNERSHIP_LEGAL")
        };

        foreach (var (type, assetIdsQuery, errorCode) in assetChecks)
        {
            var conflictExists = await (
                from ac in context.AssetCoOwnerships
                where ac.PersonId == merged.Id && ac.AssetType == type && assetIdsQuery.Contains(ac.AssetId)
                select ac
            ).AnyAsync(cancellationToken);

            if (conflictExists)
                throw new RestApiResponseException(errorCode);
        }
    }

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
                return (a, b, true);
            return (b, a, true);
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

        return a.VerificationStatus > b.VerificationStatus;
    }

    private static void CopyPersonalData(Person retained, Person merged)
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

        retained.VerificationStatus = merged.VerificationStatus;
    }

    public async Task CreateAsync(
        Guid mergedPersonId,
        Guid retainedPersonId,
        CancellationToken cancellationToken)
    {
        var history = new PersonMergeHistory
        {
            MergedPersonId = mergedPersonId,
            RetainedPersonId = retainedPersonId,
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

        await context.SaveChangesAsync(cancellationToken);
    }

    private string GenerateUniqueSocialCard()
    {
        string card;
        do
        {
            var letter = (char)('A' + Random.Shared.Next(0, 26));
            card = letter + Random.Shared.NextInt64(100000000, 999999999).ToString();
        }
        while (context.People.Any(p => p.SocialCard == card));

        return card;
    }
}
