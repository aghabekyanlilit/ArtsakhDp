using ArtsakhApp.Application.Lands.Models.Queries;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Lands;
public partial class LandService
{
    private IQueryable<Land> BuildLandsQuery(GetPaginatedLandsQuery query)
    {
        var landsQueryable = context.Lands
         .AsNoTracking()
         .Include(l => l.Person)
              .ThenInclude(p => p.PersonTranslations)
         .Include(b => b.LegalPerson)
         .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Code))
            landsQueryable = landsQueryable.Where(u => u.Code!.Contains(query.Code));

        if (!string.IsNullOrWhiteSpace(query.CertificateNumber))
            landsQueryable = landsQueryable.Where(u => u.CertificateNumber!.Contains(query.CertificateNumber));

        if (query.MinArea.HasValue)
            landsQueryable = landsQueryable.Where(x => x.Area >= query.MinArea.Value);

        if (query.MaxArea.HasValue)
            landsQueryable = landsQueryable.Where(x => x.Area <= query.MaxArea.Value);

        if (query.LandType.HasValue)
            landsQueryable = landsQueryable.Where(u => u.LandType == query.LandType.Value);

        if (query.RepublicId.HasValue)
            landsQueryable = landsQueryable.Where(u => u.Address.RepublicId == query.RepublicId);

        if (query.ProvinceId.HasValue)
            landsQueryable = landsQueryable.Where(u => u.Address.ProvinceId == query.ProvinceId);

        if (query.CommunityId.HasValue)
            landsQueryable = landsQueryable.Where(u => u.Address.CommunityId == query.CommunityId);

        if (!string.IsNullOrWhiteSpace(query.StreetAndNumber))
            landsQueryable = landsQueryable.Where(u => u.Address.StreetAndNumber.Contains(query.StreetAndNumber));

        if (query.VerificationStatus != VerificationStatus.None)
            landsQueryable = landsQueryable.Where(u => u.VerificationStatus == query.VerificationStatus);

        return landsQueryable;
    }
}
