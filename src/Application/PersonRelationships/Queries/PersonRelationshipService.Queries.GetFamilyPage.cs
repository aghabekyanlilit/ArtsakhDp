using ArtsakhApp.Application._Common.Exceptions;


using ArtsakhApp.Application.PersonRelationships.Models.Responses;
using ArtsakhApp.Application.PersonRelationships.Models.Responses.Base;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.PersonRelationships;
public partial class PersonRelationshipService
{
    public async Task<FamilyPageResponse> GetFamilyPageAsync(Guid? id, Language? language, CancellationToken cancellationToken)
    {
        var personId = id ?? CurrentPersonId;
        var isOwnFamilyPage = id == null;
        var isEmployee = currentUserService.IsEmployee();
        var currentPageLanguage = language?.ToString().ToLower();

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
                 IsPrimaryOwner = r.ToPerson.CreatedBy == currentUserService.Id ||
                                  r.ToPerson.OwnerPersonId == personId,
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
                                : !x.IsPrimaryOwner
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
                    .Where(t => (isEmployee && t.Language == currentPageLanguage) || (!isEmployee && t.Language == x.Language))
                    .Select(t => t.FirstName)
                    .FirstOrDefault()
                    ?? x.Person.PersonTranslations.Where(t => t.Language == x.Language).Select(t => t.FirstName).FirstOrDefault()
                    ?? x.Person.PersonTranslations.Select(t => t.FirstName).FirstOrDefault()
                    ?? string.Empty,

                LastName = x.Person.PersonTranslations
                    .Where(t => (isEmployee && t.Language == currentPageLanguage) || (!isEmployee && t.Language == x.Language))
                    .Select(t => t.LastName)
                    .FirstOrDefault()
                    ?? x.Person.PersonTranslations.Where(t => t.Language == x.Language).Select(t => t.LastName).FirstOrDefault()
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
            .FirstOrDefault(t => t.Language.ToString().ToLower() == (isEmployee && head.Translations.Any(t => t.Language.ToString().ToLower() == currentPageLanguage) ? currentPageLanguage : head.PreferredLanguage)) 
            ?? head.Translations.FirstOrDefault();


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
}
