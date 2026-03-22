using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application.CoOwners.Models.Commands.Create;
using ArtsakhApp.Application.CoOwners.Models.Commands.Update;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.CoOwners;
public partial class CoOwnerService
{
    public async Task<CoOwnerResponse> CreateCoOwnerAsync(CreateCoOwnerCommand request, CancellationToken cancellationToken)
    {
        var basic = request.Basic;
        var identity = request.Identity;
        var lang = LanguageHelper.ToCode(basic.Name.Language);
        var birthdate = DateTime.TryParse(basic.Birthdate, out var dt) ? dt : (DateTime?)null;

        if (string.IsNullOrWhiteSpace(identity.SocialCard) && !identity.IsLocalCitizen)
        {
            identity.SocialCard = await codeGenerator.GenerateUniqueSocialCardAsync(cancellationToken);
        }

        var isPreverified = false;
        if (identity.IsLocalCitizen && !string.IsNullOrWhiteSpace(identity.SocialCard))
        {
            isPreverified = await context.PreverifiedSocialCards
                .AsNoTracking()
                .AnyAsync(p => p.SocialCard == identity.SocialCard, cancellationToken);
        }

        var person = new Person
        {
            IsLocalCitizen = identity.IsLocalCitizen,
            SocialCard = identity.SocialCard,
            Birthdate = birthdate ?? default,
            IsPreverified = isPreverified,
            PersonTranslations = new List<PersonTranslation>
            {
                new PersonTranslation
                {
                    Language = lang,
                    FirstName = basic.Name.FirstName,
                    MiddleName = basic.Name.MiddleName,
                    LastName = basic.Name.LastName,
                }
            }
        };

        await context.People.AddAsync(person, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        await actionHistoryService.CreateAsync(
               entityId: person.Id,
               entityType: EntityType.CoOwner,
               eventType: HistoryEventType.Created,
               targetDisplayName: person.SocialCard,
               cancellationToken: cancellationToken
        );

        return new CoOwnerResponse
        {
            Id = person.Id,
            SocialCard = person.SocialCard,
            FullName = $"{basic.Name.FirstName} {basic.Name.LastName}".Trim(),
            Birthdate = person.Birthdate
        };
    }

    public async Task UpdateCoOwnerAsync(UpdateCoOwnerCommand request, CancellationToken cancellationToken)
    {
        var basic = request.Basic;
        var identity = request.Identity;
        var lang = LanguageHelper.ToCode(basic.Name.Language);
        var birthdate = DateTime.TryParse(basic.Birthdate, out var dt) ? dt : (DateTime?)null;

        var person = await context.People
            .Include(p => p.PersonTranslations)
            .FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Person), request.Id);

        if (!context.AssetCoOwnerships.Any(a => a.PersonId == person.Id))
        {
            throw new InvalidOperationException("The specified person is not a co-owner of any asset.");
        }

        if (await context.Users.AnyAsync(u => u.PersonId == person.Id, cancellationToken))
        {
            throw new InvalidOperationException("Cannot update a person that is linked to a system user.");
        }

        if (person.VerificationStatus == VerificationStatus.Approved)
        {
            throw new InvalidOperationException("Cannot update a person that has already been approved.");
        }

        if (string.IsNullOrWhiteSpace(identity.SocialCard) && !identity.IsLocalCitizen)
        {
            identity.SocialCard = await codeGenerator.GenerateUniqueSocialCardAsync(cancellationToken);
        }

        var isPreverified = false;
        if (identity.IsLocalCitizen && !string.IsNullOrWhiteSpace(identity.SocialCard))
        {
            isPreverified = await context.PreverifiedSocialCards
                .AsNoTracking()
                .AnyAsync(p => p.SocialCard == identity.SocialCard, cancellationToken);
        }

        person.IsLocalCitizen = identity.IsLocalCitizen;
        person.SocialCard = identity.SocialCard;
        person.Birthdate = birthdate ?? default;
        person.IsPreverified = isPreverified;

        var translation = person.PersonTranslations.FirstOrDefault(t => t.Language == lang);
        if (translation != null)
        {
            translation.FirstName = basic.Name.FirstName;
            translation.MiddleName = basic.Name.MiddleName;
            translation.LastName = basic.Name.LastName;
        }
        else
        {
            person.PersonTranslations.Add(new PersonTranslation
            {
                Language = lang,
                FirstName = basic.Name.FirstName,
                MiddleName = basic.Name.MiddleName,
                LastName = basic.Name.LastName
            });
        }

        await context.SaveChangesAsync(cancellationToken);

        await actionHistoryService.CreateAsync(
               entityId: person.Id,
               entityType: EntityType.CoOwner,
               eventType: HistoryEventType.Updated,
               targetDisplayName: person.SocialCard,
               cancellationToken: cancellationToken
        );
    }
}
