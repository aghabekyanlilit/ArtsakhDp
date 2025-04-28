using ArtsakhApp.Application.Common.Exceptions;
using ArtsakhApp.Application.Common.Helpers;
using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Application.People;
using ArtsakhApp.Application.People.Models;
using ArtsakhApp.Application.PersonRelationships.Models;
using ArtsakhApp.Domain.Entities;

namespace ArtsakhApp.Application.PersonRelationships;
public class PersonRelationshipService(
    IApplicationDbContext context,
    IPersonService personService,
    IUser userProvider) : IPersonRelationshipService
{
    public async Task<Result> AddFamilyMembersAsync(AddFamilyMembersRequest request, CancellationToken cancellationToken)
    {
        if (!userProvider.Id.HasValue)
        {
            throw new NotFoundException("CurrentUser is null.");
        }

        await context.BeginTransactionAsync();

        var socialCards = request.FamilyMembers
            .Select(x => x.Person?.SocialCard)
            .Where(sc => !string.IsNullOrWhiteSpace(sc))
            .Distinct()
            .ToList();

        var existingPersons = await context.People
            .Where(p => socialCards.Contains(p.SocialCard!))
            .ToDictionaryAsync(p => p.SocialCard!, cancellationToken);

        foreach (var memberRequest in request.FamilyMembers)
        {
            var personRequest = memberRequest.Person;
            if (personRequest == null)
                continue;

            Person? existingPerson = null;
            if (!string.IsNullOrWhiteSpace(personRequest.SocialCard))
            {
                existingPersons.TryGetValue(personRequest.SocialCard, out existingPerson);
            }

            Guid familyMemberId;
            if (existingPerson != null)
            {
                familyMemberId = existingPerson.Id;

                var personNameRequest = new PersonNameRequest
                {
                    Firstname = personRequest.Firstname,
                    Lastname = personRequest.Lastname,
                    Middlename = personRequest.Middlename,
                    Language = personRequest.Language
                };

                bool updated = UpdatePersonNames(existingPerson, personNameRequest);

                if (updated)
                {
                    context.People.Update(existingPerson);
                }
            }
            else
            {
                familyMemberId = await personService.CreatePersonAsync(personRequest, cancellationToken);
            }

            var relationship = new PersonRelationship
            {
                FromPersonId = userProvider.Id.Value,
                ToPersonId = familyMemberId,
                RelationshipType = memberRequest.RelationshipType,
                Language = personRequest.Language
            };

            context.PersonRelationships.Add(relationship);
        }

        await context.SaveChangesAsync(cancellationToken);
        await context.CommitTransactionAsync();

        return Result.Success();
    }

    private static bool UpdatePersonNames(Person existingPerson, PersonNameRequest personNameRequest)
    {
        bool updated = false;
        var lang = LanguageHelper.ToCode(personNameRequest.Language);

        updated |= UpdateLanguageField(existingPerson.Firstname ??= new(), lang, personNameRequest.Firstname);
        updated |= UpdateLanguageField(existingPerson.Lastname ??= new(), lang, personNameRequest.Lastname);
        updated |= UpdateLanguageField(existingPerson.Middlename ??= new(), lang, personNameRequest.Middlename);

        return updated;
    }

    private static bool UpdateLanguageField(Dictionary<string, string> field, string lang, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value) && !field.ContainsKey(lang))
        {
            field[lang] = value;
            return true;
        }
        return false;
    }
}
