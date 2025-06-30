using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.Addresses.Models.Responses;
using ArtsakhApp.Application.Common.Exceptions;
using ArtsakhApp.Application.FileMetadataEntries.Models.Responses;
using ArtsakhApp.Application.People.Models.Queries;
using ArtsakhApp.Application.People.Models.Responses;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People;
public partial class PersonService
{
    public async Task<PersonDetailResponse?> GetBySocialCardAsync(GetPersonBySocialCardQuery request, CancellationToken cancellationToken)
    {
        var person = await context.People
            .AsNoTracking()
            .Include(x => x.RegistrationAddress)
            .Include(p => p.ResidentialAddress)
            .Include(p => p.Birthplace)
            .Include(p => p.PersonFiles)
                .ThenInclude(pf => pf.FileMetadata)
            .Include(p => p.PersonTranslations)
            .FirstOrDefaultAsync(p => p.SocialCard == request.SocialCard, cancellationToken)
            ?? throw new NotFoundException(nameof(Person), request.SocialCard);

        var response = MapBaseResponse(person, request.Language);

        response.RegistrationAddressResponse = MapAddress(person.RegistrationAddress, person.RegistrationAddressId);
        response.ResidentialAddressResponse = MapAddress(person.ResidentialAddress, person.ResidentialAddressId);
        response.BirthplaceResponse = MapAddress(person.Birthplace, person.BirthplaceId);

        return response;
    }

    public async Task<PersonDetailResponse> GetPersonDetailByIdAsync(Guid personId, Language? lang, CancellationToken cancellationToken)
    {
        var person = await context.People
            .AsNoTracking()
            .Include(p => p.PersonFiles)
                .ThenInclude(pf => pf.FileMetadata)
            .Include(p => p.PersonTranslations)
            .FirstOrDefaultAsync(p => p.Id == personId, cancellationToken)
            ?? throw new NotFoundException(nameof(Person), personId);

        var language = lang ?? await context.PersonRelationships
            .AsNoTracking()
            .Where(r => r.ToPersonId == personId && r.FromPersonId == currentUserService.PersonId)
            .Select(r => r.Language)
            .FirstOrDefaultAsync(cancellationToken);

        var response = MapBaseResponse(person, language);

        response.RegistrationAddressResponse = MapAddressLocalized(person.RegistrationAddress, LanguageHelper.ToCode(language));
        response.ResidentialAddressResponse = MapAddressLocalized(person.ResidentialAddress, LanguageHelper.ToCode(language));
        response.BirthplaceResponse = MapAddressLocalized(person.RegistrationAddress, LanguageHelper.ToCode(language));

        return response;
    }

    public async Task<PersonNameResponse?> GetNameBySocialCardAsync(GetPersonBySocialCardQuery request, CancellationToken cancellationToken)
    {
        var person = await context.People
            .AsNoTracking()
            .Include(p => p.PersonTranslations)
            .Where(p => p.SocialCard == request.SocialCard)
            .FirstOrDefaultAsync(cancellationToken);

        if (person == null) return null;

        var langCode = LanguageHelper.ToCode(request.Language);
        var firstname = TranslationHelper.GetLocalizedValue(person.PersonTranslations, langCode, t => t.Firstname);
        var lastname = TranslationHelper.GetLocalizedValue(person.PersonTranslations, langCode, t => t.Lastname);

        return new PersonNameResponse
        {
            Firstname = firstname,
            Lastname = lastname
        };
    }

    private PersonDetailResponse MapBaseResponse(Person person, Language language)
    {
        var langCode = LanguageHelper.ToCode(language);
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();

        return new PersonDetailResponse
        {
            Firstname = TranslationHelper.GetLocalizedValue(person.PersonTranslations, langCode, t => t.Firstname),
            Lastname = TranslationHelper.GetLocalizedValue(person.PersonTranslations, langCode, t => t.Lastname),
            Middlename = TranslationHelper.GetLocalizedValue(person.PersonTranslations, langCode, t => t.Middlename),
            IsLocalCitizen = person.IsLocalCitizen,
            SocialCard = person.SocialCard,
            Birthdate = person.Birthdate,
            IdentityDocumentType = person.IdentityDocumentType,
            IdentityDocumentNumber = person.IdentityDocumentNumber,
            DocumentIssueDate = person.DocumentIssueDate,
            DocumentExpiryDate = person.DocumentExpiryDate,
            DocumentIssuer = person.DocumentIssuer,
            Gender = person.Gender,
            AddressMatches = person.AddressMatches,
            Education = person.Education,
            Degree = person.Degree,
            Profession = person.Profession,
            Occupation = person.Occupation,
            StudyInstitution = person.StudyInstitution,
            HealthCondition = person.HealthCondition,
            DependentsCount = person.DependentsCount,
            IsWillingToReturnToHomeland = person.IsWillingToReturnToHomeland,
            ReturnToHomelandComment = person.ReturnToHomelandComment,
            NeedsFinancialAssistance = person.NeedsFinancialAssistance,
            FinancialAssistanceNeedComment = person.FinancialAssistanceNeedComment,
            IsWillingToProvideFinancialAssistance = person.IsWillingToProvideFinancialAssistance,
            FinancialAssistanceOfferComment = person.FinancialAssistanceOfferComment,
            HasPropertyInArtsakh = person.HasPropertyInArtsakh,
            RegistrationAddressResponse = MapAddress(person.RegistrationAddress, person.RegistrationAddressId),
            PersonFiles = person.PersonFiles.Select(f => new FileMetadataResponse
            {
                Id = f.FileMetadata.Id,
                Filename = f.FileMetadata.Filename,
                Path = f.FileMetadata.Path,
                FileSize = f.FileMetadata.FileSize,
                Extenstion = f.FileMetadata.Extenstion,
                CopyPath = $"{copyPath}/{f.FileMetadata.Path}"
            }).ToList()
        };
    }

    private static AddressResponse? MapAddress(Address? address, Guid? addressId)
    {
        return address == null
            ? null
            : new AddressResponse
        {
            Id = addressId ?? Guid.Empty,
            RepublicId = address.RepublicId,
            ProvinceId = address.ProvinceId,
            CommunityId = address.CommunityId,
            StreetAndNumber = address.StreetAndNumber
        };
    }

    private static AddressResponse? MapAddressLocalized(Address? address, string? langCode)
    {
        if (address == null)
            return null;

        string GetLocalizedName<TContent>(IEnumerable<TContent>? contents, Func<TContent, string?> selector)
            where TContent : class
        {
            if (contents == null || !contents.Any())
                return string.Empty;

            var exactMatch = contents.FirstOrDefault(t =>
                string.Equals(
                    (string)t.GetType().GetProperty("Language")!.GetValue(t)!,
                    langCode,
                    StringComparison.OrdinalIgnoreCase));

            if (exactMatch != null)
                return selector(exactMatch) ?? string.Empty;

            return selector(contents.First()) ?? string.Empty;
        }

        return new AddressResponse
        {
            RepublicName = GetLocalizedName(address.Republic?.RepublicContents, t => (string?)t.GetType().GetProperty("RepublicName")?.GetValue(t)),
            ProvinceName = GetLocalizedName(address.Province?.ProvinceContents, t => (string?)t.GetType().GetProperty("ProvinceName")?.GetValue(t)),
            CommunityName = GetLocalizedName(address.Community?.CommunityContents, t => (string?)t.GetType().GetProperty("CommunityName")?.GetValue(t)),
            StreetAndNumber = address.StreetAndNumber
        };
    }
}
