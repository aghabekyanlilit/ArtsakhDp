using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.ActionHistories;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application.CoOwners.Models.Commands.Create;
using ArtsakhApp.Application.CoOwners.Models.Commands.Update;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.People.Models.Queries;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.CoOwners;
public class CoOwnerService(
    IApplicationDbContext context,
    ICodeGenerator codeGenerator,
    ICurrentUserService currentUserService,
    IActionHistoryService actionHistoryService) : ICoOwnerService
{
    public async Task<CoOwnerResponse> CreateCoOwnerAsync(CreateCoOwnerCommand request, CancellationToken cancellationToken)
    {
        var basic = request.Basic;
        var lang = LanguageHelper.ToCode(basic.Name.Language);
        var birthdate = DateTime.TryParse(basic.Birthdate, out var dt) ? dt : (DateTime?)null;

        if (string.IsNullOrWhiteSpace(basic.SocialCard) && !basic.IsLocalCitizen)
        {
            basic.SocialCard = await codeGenerator.GenerateUniqueSocialCardAsync(cancellationToken);
        }

        var isPreverified = false;
        if (basic.IsLocalCitizen && !string.IsNullOrWhiteSpace(basic.SocialCard))
        {
            isPreverified = await context.PreverifiedSocialCards
                .AsNoTracking()
                .AnyAsync(p => p.SocialCard == basic.SocialCard, cancellationToken);
        }

        var person = new Person
        {
            IsLocalCitizen = basic.IsLocalCitizen,
            SocialCard = basic.SocialCard,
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
               eventType: HistoryEventType.Create,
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

        if (string.IsNullOrWhiteSpace(basic.SocialCard) && !basic.IsLocalCitizen)
        {
            basic.SocialCard = await codeGenerator.GenerateUniqueSocialCardAsync(cancellationToken);
        }

        var isPreverified = false;
        if (basic.IsLocalCitizen && !string.IsNullOrWhiteSpace(basic.SocialCard))
        {
            isPreverified = await context.PreverifiedSocialCards
                .AsNoTracking()
                .AnyAsync(p => p.SocialCard == basic.SocialCard, cancellationToken);
        }

        person.IsLocalCitizen = basic.IsLocalCitizen;
        person.SocialCard = basic.SocialCard;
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
               eventType: HistoryEventType.Update,
               targetDisplayName: person.SocialCard,
               cancellationToken: cancellationToken
        );
    }

    public async Task<Result<CoOwnerResponse?>> GetCoOwnerBySocialCardAsync(
        GetPersonByIdentityQuery request, 
        CancellationToken cancellationToken)
    {
        var person = await context.People
            .AsNoTracking()
            .Include(p => p.PersonTranslations)
            .FirstOrDefaultAsync(p => p.SocialCard == request.SocialCard, cancellationToken);

        var currentPersonId = currentUserService.PersonId;
        var currentPerson = await context.People
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == currentPersonId, cancellationToken);

        if (currentPerson != null && currentPerson.SocialCard == request.SocialCard)
            return AppErrors.PersonErrors.DataMismatch;

        if (person == null)
        {
            if (UniqueSocialNumberGenerator.IsSystemGeneratedSSN(request.SocialCard))
            {
                return AppErrors.PersonErrors.InvalidSSN;
            }

            return Result<CoOwnerResponse?>.Success(null);
        }

        if (DateTime.TryParse(request.Birthdate, out var birthdate))
        {
            if (person.Birthdate.Date != birthdate.Date)
                return AppErrors.PersonErrors.DataMismatch;
        }

        var langCode = LanguageHelper.ToCode(request.Language);
        var fullName = TranslationHelper.GetLocalizedValue(person.PersonTranslations, langCode, t => t.FirstName) + " " +
                          NameHelper.GetLastNameInitial(TranslationHelper.GetLocalizedValue(person.PersonTranslations, langCode, t => t.LastName));

        return Result<CoOwnerResponse?>.Success(
           new CoOwnerResponse
           {
               Id = person.Id,
               FullName = fullName,
               SocialCard = person.SocialCard,
           });
    }
}
