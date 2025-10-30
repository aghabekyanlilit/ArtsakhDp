using ArtsakhApp.Application.Buildings.Models.Queries;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Buildings;
public partial class BuildingService
{
    private IQueryable<Building> BuildBuildingsQuery(GetPaginatedBuildingsQuery query)
    {
        var buildingsQueryable = context.Buildings
            .AsNoTracking()
            .Include(b => b.Person)
                .ThenInclude(p => p.PersonTranslations)
            .Include(b => b.LegalPerson)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Code))
            buildingsQueryable = buildingsQueryable.Where(u => u.Code!.Contains(query.Code));

        if (!string.IsNullOrWhiteSpace(query.CertificateNumber))
            buildingsQueryable = buildingsQueryable.Where(u => u.CertificateNumber!.Contains(query.CertificateNumber));

        if (query.MinArea.HasValue)
            buildingsQueryable = buildingsQueryable.Where(x => x.Area >= query.MinArea.Value);

        if (query.MaxArea.HasValue)
            buildingsQueryable = buildingsQueryable.Where(x => x.Area <= query.MaxArea.Value);

        if (query.BuildingType.HasValue)
            buildingsQueryable = buildingsQueryable.Where(u => u.BuildingType == query.BuildingType.Value);

        if (query.RepublicId.HasValue)
            buildingsQueryable = buildingsQueryable.Where(u => u.RegistrationAddress.RepublicId == query.RepublicId);

        if (query.ProvinceId.HasValue)
            buildingsQueryable = buildingsQueryable.Where(u => u.RegistrationAddress.ProvinceId == query.ProvinceId);

        if (query.CommunityId.HasValue)
            buildingsQueryable = buildingsQueryable.Where(u => u.RegistrationAddress.CommunityId == query.CommunityId);

        if (!string.IsNullOrWhiteSpace(query.StreetAndNumber))
            buildingsQueryable = buildingsQueryable.Where(u => u.RegistrationAddress.StreetAndNumber.Contains(query.StreetAndNumber));

        if (query.VerificationStatus != VerificationStatus.None)
            buildingsQueryable = buildingsQueryable.Where(u => u.VerificationStatus == query.VerificationStatus);

        return buildingsQueryable;
    }
}
