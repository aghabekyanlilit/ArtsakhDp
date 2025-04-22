using ArtsakhApp.Application.Common.Exceptions;
using ArtsakhApp.Application.Common.Helpers;
using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Application.People.Models;
using ArtsakhApp.Application.People.Responses;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People;
public class PersonService(
    IApplicationDbContext context) : IPersonService
{
    public async Task<Guid> StartPersonProfileAsync(PersonBasicDto dto, CancellationToken cancellationToken)
    {
        var lang = LanguageHelper.ToCode(dto.Language);

        var person = new Person
        {
            Firstname = string.IsNullOrWhiteSpace(dto.Firstname)
                ? null
                : new Dictionary<string, string> { [lang] = dto.Firstname },

            Lastname = string.IsNullOrWhiteSpace(dto.Lastname)
                ? null
                : new Dictionary<string, string> { [lang] = dto.Lastname },

            Middlename = string.IsNullOrWhiteSpace(dto.Middlename)
                ? null
                : new Dictionary<string, string> { [lang] = dto.Middlename },

            Birthdate = dto.Birthdate,
            PhoneNumber = dto.PhoneNumber,
            Email = dto.Email
        };

        await context.People.AddAsync(person, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        return person.Id;
    }
    public async Task CompletePersonProfileAsync(Guid personId, PersonExtendedDto dto, CancellationToken cancellationToken)
    {
        var person = await context.People.FindAsync(personId, cancellationToken);
        if (person == null)
            throw new NotFoundException();

        person.IdentifierNumber = dto.IdentifierNumber;
        person.IdentityDocumentType = dto.IdentityDocumentType;
        person.IdentityDocumentNumber = dto.IdentityDocumentNumber;
        person.DocumentIssueDate = dto.DocumentIssueDate;
        person.DocumentExpiryDate = dto.DocumentExpiryDate;
        person.DocumentIssuer = dto.DocumentIssuer;
        person.Gender = dto.Gender;
        person.Education = dto.Education;
        person.Degree = dto.Degree;
        person.Profession = dto.Profession;
        person.Occupation = dto.Occupation;
        person.StudyInstitution = dto.StudyInstitution;
        person.HealthCondition = dto.HealthCondition;
        person.DependentsCount = dto.DependentsCount;
        person.IsWillingToReturnToHomeland = dto.IsWillingToReturnToHomeland;
        person.NeedsFinancialAssistance = dto.NeedsFinancialAssistance;
        person.IsWillingToProvideFinancialAssistance = dto.IsWillingToProvideFinancialAssistance;
        person.HasPropertyInArtsakh = dto.HasPropertyInArtsakh;

        await context.SaveChangesAsync(cancellationToken);
    }
    public async Task<Guid> CreatePersonAsync(FullPersonDto dto, CancellationToken cancellationToken)
    {
        var lang = LanguageHelper.ToCode(dto.Language);

        var person = new Person
        {
            Firstname = string.IsNullOrWhiteSpace(dto.Firstname)
                ? null
                : new Dictionary<string, string> { [lang] = dto.Firstname },

            Lastname = string.IsNullOrWhiteSpace(dto.Lastname)
                ? null
                : new Dictionary<string, string> { [lang] = dto.Lastname },

            Middlename = string.IsNullOrWhiteSpace(dto.Middlename)
                ? null
                : new Dictionary<string, string> { [lang] = dto.Middlename },

            SocialCard = dto.SocialCard,
            Birthdate = dto.Birthdate,
            PhoneNumber = dto.PhoneNumber,
            Email = dto.Email,
            IdentifierNumber = dto.IdentifierNumber,
            IdentityDocumentType = dto.IdentityDocumentType,
            IdentityDocumentNumber = dto.IdentityDocumentNumber,
            DocumentIssueDate = dto.DocumentIssueDate,
            DocumentExpiryDate = dto.DocumentExpiryDate,
            DocumentIssuer = dto.DocumentIssuer,
            Gender = dto.Gender,
            Education = dto.Education,
            Degree = dto.Degree,
            Profession = dto.Profession,
            Occupation = dto.Occupation,
            StudyInstitution = dto.StudyInstitution,
            HealthCondition = dto.HealthCondition,
            DependentsCount = dto.DependentsCount,
            IsWillingToReturnToHomeland = dto.IsWillingToReturnToHomeland,
            NeedsFinancialAssistance = dto.NeedsFinancialAssistance,
            IsWillingToProvideFinancialAssistance = dto.IsWillingToProvideFinancialAssistance,
            HasPropertyInArtsakh = dto.HasPropertyInArtsakh
        };

        await context.People.AddAsync(person, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        return person.Id;
    }

    public async Task<PersonResponse?> GetBySocialCardAsync(string socialCard, CancellationToken cancellationToken)
    {
        var person = await context.People
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.SocialCard == socialCard, cancellationToken);

        return person == null ? null : MapToResponse(person, Language.Hy);
    }

    public async Task<PersonResponse?> GetByIdentifierNumberAsync(string identifierNumber, CancellationToken cancellationToken)
    {
        var person = await context.People
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.IdentifierNumber == identifierNumber, cancellationToken);

        return person == null ? null : MapToResponse(person, Language.Hy);
    }

    public async Task EnsureLanguageFieldsExistAsync(Guid personId, Language language, PersonBasicDto dto, CancellationToken cancellationToken)
    {
        var person = await context.People.FindAsync(personId, cancellationToken);
        if (person == null) return;

        var lang = LanguageHelper.ToCode(language);

        if (!string.IsNullOrWhiteSpace(dto.Firstname))
        {
            person.Firstname ??= new Dictionary<string, string>();
            if (!person.Firstname.ContainsKey(lang))
                person.Firstname[lang] = dto.Firstname;
        }

        if (!string.IsNullOrWhiteSpace(dto.Lastname))
        {
            person.Lastname ??= new Dictionary<string, string>();
            if (!person.Lastname.ContainsKey(lang))
                person.Lastname[lang] = dto.Lastname;
        }

        if (!string.IsNullOrWhiteSpace(dto.Middlename))
        {
            person.Middlename ??= new Dictionary<string, string>();
            if (!person.Middlename.ContainsKey(lang))
                person.Middlename[lang] = dto.Middlename;
        }

        context.People.Update(person);
        await context.SaveChangesAsync(cancellationToken);
    }
    private static PersonResponse MapToResponse(Person person, Language language)
    {
        var langCode = LanguageHelper.ToCode(language);

        return new PersonResponse
        {
            Id = person.Id,
            Firstname = person.Firstname != null && person.Firstname.TryGetValue(langCode, out var fname) ? fname : null,
            Lastname = person.Lastname != null && person.Lastname.TryGetValue(langCode, out var lname) ? lname : null,
            Middlename = person.Middlename != null && person.Middlename.TryGetValue(langCode, out var mname) ? mname : null,
            SocialCard = person.SocialCard,
            IdentifierNumber = person.IdentifierNumber,
            Birthdate = person.Birthdate,
            PhoneNumber = person.PhoneNumber,
            Email = person.Email
        };
    }
}
