using ArtsakhApp.Application.Addresses;
using ArtsakhApp.Application.Common.Exceptions;
using ArtsakhApp.Application.Common.Helpers;
using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Application.People.Models;
using ArtsakhApp.Application.People.Responses;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People;
public class PersonService(
    IApplicationDbContext context, 
    IAddressService addressService) : IPersonService
{
    public async Task<Guid> StartPersonProfileAsync(PersonBasicRequest request, CancellationToken cancellationToken)
    {
        var lang = LanguageHelper.ToCode(request.Language);

        var person = new Person
        {
            Firstname = string.IsNullOrWhiteSpace(request.Firstname)
                ? null
                : new Dictionary<string, string> { [lang] = request.Firstname },

            Lastname = string.IsNullOrWhiteSpace(request.Lastname)
                ? null
                : new Dictionary<string, string> { [lang] = request.Lastname },

            Middlename = string.IsNullOrWhiteSpace(request.Middlename)
                ? null
                : new Dictionary<string, string> { [lang] = request.Middlename },

            SocialCard = request.SocialCard,
            Birthdate = request.Birthdate,
            PhoneNumber = request.PhoneNumber,
            Email = request.Email
        };

        await context.People.AddAsync(person, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        return person.Id;
    }
    public async Task CompletePersonProfileAsync(PersonExtendedRequest request, CancellationToken cancellationToken)
    {
        var person = await context.People.FindAsync(request.PersonId, cancellationToken);
        if (person == null)
            throw new NotFoundException("Person not found");

        person.IdentifierNumber = request.IdentifierNumber;
        person.IdentityDocumentType = request.IdentityDocumentType;
        person.IdentityDocumentNumber = request.IdentityDocumentNumber;
        person.DocumentIssueDate = request.DocumentIssueDate;
        person.DocumentExpiryDate = request.DocumentExpiryDate;
        person.DocumentIssuer = request.DocumentIssuer;
        person.Gender = request.Gender;
        person.Education = request.Education;
        person.Degree = request.Degree;
        person.Profession = request.Profession;
        person.Occupation = request.Occupation;
        person.StudyInstitution = request.StudyInstitution;
        person.HealthCondition = request.HealthCondition;
        person.DependentsCount = request.DependentsCount;
        person.IsWillingToReturnToHomeland = request.IsWillingToReturnToHomeland;
        person.NeedsFinancialAssistance = request.NeedsFinancialAssistance;
        person.IsWillingToProvideFinancialAssistance = request.IsWillingToProvideFinancialAssistance;
        person.HasPropertyInArtsakh = request.HasPropertyInArtsakh;

        if (request.RegistrationAddress != null)
        {
            var registrationAddress = await addressService.CreateAddressAsync(request.RegistrationAddress, cancellationToken);
            person.RegistrationAddressId = registrationAddress.Item1;
            person.RegistrationBrief = registrationAddress.Item2;
        }

        if (request.ResidentialAddress != null)
        {
            var residentialAddress = await addressService.CreateAddressAsync(request.ResidentialAddress, cancellationToken);
            person.ResidentialAddressId = residentialAddress.Item1;
            person.RegistrationBrief = residentialAddress.Item2;
        }

        if (request.Birthplace != null)
        {
            var birthplace = await addressService.CreateAddressAsync(request.Birthplace, cancellationToken);
            person.BirthplaceId = birthplace.Item1;
            person.BirthplaceBrief = birthplace.Item2;
        }

        await context.SaveChangesAsync(cancellationToken);
    }
    public async Task<Guid> CreatePersonAsync(FullPersonRequest request, CancellationToken cancellationToken)
    {
        var lang = LanguageHelper.ToCode(request.Language);

        var person = new Person
        {
            Firstname = string.IsNullOrWhiteSpace(request.Firstname)
                ? null
                : new Dictionary<string, string> { [lang] = request.Firstname },

            Lastname = string.IsNullOrWhiteSpace(request.Lastname)
                ? null
                : new Dictionary<string, string> { [lang] = request.Lastname },

            Middlename = string.IsNullOrWhiteSpace(request.Middlename)
                ? null
                : new Dictionary<string, string> { [lang] = request.Middlename },

            SocialCard = request.SocialCard,
            Birthdate = request.Birthdate,
            PhoneNumber = request.PhoneNumber,
            Email = request.Email,
            IdentifierNumber = request.IdentifierNumber,
            IdentityDocumentType = request.IdentityDocumentType,
            IdentityDocumentNumber = request.IdentityDocumentNumber,
            DocumentIssueDate = request.DocumentIssueDate,
            DocumentExpiryDate = request.DocumentExpiryDate,
            DocumentIssuer = request.DocumentIssuer,
            Gender = request.Gender,
            Education = request.Education,
            Degree = request.Degree,
            Profession = request.Profession,
            Occupation = request.Occupation,
            StudyInstitution = request.StudyInstitution,
            HealthCondition = request.HealthCondition,
            DependentsCount = request.DependentsCount,
            IsWillingToReturnToHomeland = request.IsWillingToReturnToHomeland,
            NeedsFinancialAssistance = request.NeedsFinancialAssistance,
            IsWillingToProvideFinancialAssistance = request.IsWillingToProvideFinancialAssistance,
            HasPropertyInArtsakh = request.HasPropertyInArtsakh
        };

        if (request.RegistrationAddress != null)
        {
            var registrationAddress = await addressService.CreateAddressAsync(request.RegistrationAddress, cancellationToken);
            person.RegistrationAddressId = registrationAddress.Item1;
            person.RegistrationBrief = registrationAddress.Item2;
        }

        if (request.ResidentialAddress != null)
        {
            var residentialAddress = await addressService.CreateAddressAsync(request.ResidentialAddress, cancellationToken);
            person.ResidentialAddressId = residentialAddress.Item1;
            person.RegistrationBrief = residentialAddress.Item2;
        }

        if (request.Birthplace != null)
        {
            var birthplace = await addressService.CreateAddressAsync(request.Birthplace, cancellationToken);
            person.BirthplaceId = birthplace.Item1;
            person.BirthplaceBrief = birthplace.Item2;
        }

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

    public async Task EnsureLanguageFieldsExistAsync(Guid personId, Language language, PersonBasicRequest dto, CancellationToken cancellationToken)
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
