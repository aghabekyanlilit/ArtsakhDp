using ArtsakhApp.Application.LegalPeople.Models.Queries;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.LegalPeople;
public partial class LegalPersonService
{
    private IQueryable<LegalPerson> BuildLegalPeopleQuery(GetPaginatedLegalPeopleQuery query)
    {
        var legalPeopleQueryable = context.LegalPeople
             .AsNoTracking()
             .Include(lp => lp.Person)
                .ThenInclude(p => p.PersonTranslations)
             .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Code))
            legalPeopleQueryable = legalPeopleQueryable.Where(u => u.Code!.Contains(query.Code));

        if (!string.IsNullOrWhiteSpace(query.Name))
            legalPeopleQueryable = legalPeopleQueryable.Where(u => u.Name!.Contains(query.Name));

        if (!string.IsNullOrWhiteSpace(query.TaxNumber))
            legalPeopleQueryable = legalPeopleQueryable.Where(u => u.TaxNumber!.Contains(query.TaxNumber));

        if (query.OrganizationType.HasValue)
            legalPeopleQueryable = legalPeopleQueryable.Where(u => u.OrganizationType == query.OrganizationType.Value);

        if (!string.IsNullOrWhiteSpace(query.RegistrationNumber))
            legalPeopleQueryable = legalPeopleQueryable.Where(u => u.RegistrationNumber!.Contains(query.RegistrationNumber));

        if (DateTime.TryParse(query.RegistrationDateStart, out var startDate))
            legalPeopleQueryable = legalPeopleQueryable.Where(u => u.RegistrationDate >= startDate.Date);

        if (DateTime.TryParse(query.RegistrationDateEnd, out var endDate))
            legalPeopleQueryable = legalPeopleQueryable.Where(u => u.RegistrationDate <= endDate.Date);

        if (query.MinOwnershipPercentage.HasValue)
            legalPeopleQueryable = legalPeopleQueryable.Where(x => x.OwnershipPercentage >= query.MinOwnershipPercentage.Value);

        if (query.MaxOwnershipPercentage.HasValue)
            legalPeopleQueryable = legalPeopleQueryable.Where(x => x.OwnershipPercentage <= query.MaxOwnershipPercentage.Value);

        if (query.RepublicId.HasValue)
            legalPeopleQueryable = legalPeopleQueryable.Where(u => u.Address.RepublicId == query.RepublicId);

        if (query.ProvinceId.HasValue)
            legalPeopleQueryable = legalPeopleQueryable.Where(u => u.Address.ProvinceId == query.ProvinceId);

        if (query.CommunityId.HasValue)
            legalPeopleQueryable = legalPeopleQueryable.Where(u => u.Address.CommunityId == query.CommunityId);

        if (!string.IsNullOrWhiteSpace(query.StreetAndNumber))
            legalPeopleQueryable = legalPeopleQueryable.Where(u => u.Address.StreetAndNumber.Contains(query.StreetAndNumber));

        if (query.VerificationStatus != VerificationStatus.None)
            legalPeopleQueryable = legalPeopleQueryable.Where(u => u.VerificationStatus == query.VerificationStatus);

        return legalPeopleQueryable;
    }
}
