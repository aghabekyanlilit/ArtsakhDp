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
            .Include(p => p.PersonFiles)
            .AsSplitQuery()
            .Where(p => p.Id == request.FirstPersonId || p.Id == request.SecondPersonId)
            .ToListAsync(cancellationToken);

        if (people.Count != 2)
            throw new NotFoundException(nameof(Person), request.FirstPersonId + " or " + request.SecondPersonId);

        var personA = people.First(p => p.Id == request.FirstPersonId);
        var personB = people.First(p => p.Id == request.SecondPersonId);

        if (personA.MergedToPersonId.HasValue ||
            await context.People.AnyAsync(p => p.MergedToPersonId == personA.Id, cancellationToken) ||
            personB.MergedToPersonId.HasValue ||
            await context.People.AnyAsync(p => p.MergedToPersonId == personB.Id, cancellationToken))
        {
            throw new RestApiResponseException("MERGE_CONFLICT_DETECTED");
        }

        var (retainedPerson, mergedPerson, shouldCopyData) = ChooseRetainedPerson(personA, personB);

        mergedPerson.PersonFiles = await context.PersonFiles
            .Where(f => f.PersonId == mergedPerson.Id)
            .ToListAsync(cancellationToken);

        retainedPerson.PersonFiles ??= new List<PersonFile>();
        foreach (var file in mergedPerson.PersonFiles)
        {
            file.PersonId = retainedPerson.Id;
            retainedPerson.PersonFiles.Add(file);
        }

        // Asset Co-ownerships
        retainedPerson.AssetCoOwnerships ??= new List<AssetCoOwnership>();
        foreach (var co in mergedPerson.AssetCoOwnerships)
        {
            co.PersonId = retainedPerson.Id;
            retainedPerson.AssetCoOwnerships.Add(co);
        }

        // Relationships
        mergedPerson.RelationshipsFrom ??= new List<PersonRelationship>();
        foreach (var rel in mergedPerson.RelationshipsFrom)
        {
            rel.FromPersonId = retainedPerson.Id;
            retainedPerson.RelationshipsFrom.Add(rel);
        }

        mergedPerson.RelationshipsTo ??= new List<PersonRelationship>();
        foreach (var rel in mergedPerson.RelationshipsTo)
        {
            rel.ToPersonId = retainedPerson.Id;
            retainedPerson.RelationshipsTo.Add(rel);
        }

        foreach (var t in mergedPerson.PersonTranslations)
        {
            if (!retainedPerson.PersonTranslations.Any(rt => rt.Language == t.Language))
                retainedPerson.PersonTranslations.Add(t);
        }

        if (shouldCopyData)
            CopyPersonalData(retainedPerson, mergedPerson);

        if (!retainedPerson.IsLocalCitizen && mergedPerson.IsLocalCitizen)
        {
            var retainedSocialCard = retainedPerson.SocialCard;
            var mergedSocialCard = mergedPerson.SocialCard;

            var tempSocialCard = GenerateUniqueSocialCard();

            mergedPerson.SocialCard = tempSocialCard;
            await context.SaveChangesAsync(cancellationToken);

            retainedPerson.IsLocalCitizen = true;
            retainedPerson.SocialCard = mergedSocialCard;
            retainedPerson.IsPreverified = mergedPerson.IsPreverified;

            mergedPerson.IsLocalCitizen = false;
            mergedPerson.SocialCard = retainedSocialCard;
            mergedPerson.IsPreverified = false;
        }

        mergedPerson.MergedToPersonId = retainedPerson.Id;

        await CreateAsync(mergedPerson.Id, retainedPerson.Id, cancellationToken);

        await context.SaveChangesAsync(cancellationToken);

        await actionHistoryService.CreateAsync(
            entityId: mergedPerson.Id,
            entityType: EntityType.Person,
            eventType: HistoryEventType.Update,
            targetDisplayName: mergedPerson.SocialCard,
            comment: $"Merged into person {mergedPerson.SocialCard}",
            cancellationToken: cancellationToken
        );

        await actionHistoryService.CreateAsync(
            entityId: retainedPerson.Id,
            entityType: EntityType.Person,
            eventType: HistoryEventType.Update, 
            targetDisplayName: retainedPerson.SocialCard,
            comment: $"Received merge from person {retainedPerson.SocialCard}",
            cancellationToken: cancellationToken
        );

        return retainedPerson.Id;
    }

    private static (Person Retained, Person Merged, bool CopyData) ChooseRetainedPerson(Person a, Person b)
    {
        // If both are Users
        if (a.User != null && b.User != null)
        {
            if (IsHigherVerification(a, b))
                return (a, b, true);
            return (b, a, true);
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
