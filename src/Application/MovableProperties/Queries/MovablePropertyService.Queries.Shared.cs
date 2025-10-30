using ArtsakhApp.Application.MovableProperties.Models.Queries;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.MovableProperties;
public partial class MovablePropertyService
{
    private IQueryable<MovableProperty> BuildMovablePropertiesQuery(GetPaginatedMovablePropertiesQuery query)
    {
        var movablePropertiesQueryable = context.MovableProperties
            .AsNoTracking()
            .Include(mp => mp.Person)
                .ThenInclude(p => p.PersonTranslations)
            .Include(b => b.LegalPerson)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Code))
            movablePropertiesQueryable = movablePropertiesQueryable.Where(u => u.Code!.Contains(query.Code));

        if (!string.IsNullOrWhiteSpace(query.Brand))
            movablePropertiesQueryable = movablePropertiesQueryable.Where(u => u.Brand!.Contains(query.Brand));

        if (!string.IsNullOrWhiteSpace(query.BodyType))
            movablePropertiesQueryable = movablePropertiesQueryable.Where(u => u.BodyType!.Contains(query.BodyType));

        if (DateTime.TryParse(query.ReleaseDateStart, out var startDate))
            movablePropertiesQueryable = movablePropertiesQueryable.Where(u => u.ReleaseDate >= startDate.Date);

        if (DateTime.TryParse(query.ReleaseDateEnd, out var endDate))
            movablePropertiesQueryable = movablePropertiesQueryable.Where(u => u.ReleaseDate <= endDate.Date);

        if (!string.IsNullOrWhiteSpace(query.VinCode))
            movablePropertiesQueryable = movablePropertiesQueryable.Where(u => u.VinCode!.Contains(query.VinCode));

        if (!string.IsNullOrWhiteSpace(query.RegistrationNumber))
            movablePropertiesQueryable = movablePropertiesQueryable.Where(u => u.RegistrationNumber!.Contains(query.RegistrationNumber));

        if (query.Type.HasValue)
            movablePropertiesQueryable = movablePropertiesQueryable.Where(u => u.Type == query.Type);

        if (query.VerificationStatus != VerificationStatus.None)
            movablePropertiesQueryable = movablePropertiesQueryable.Where(u => u.VerificationStatus == query.VerificationStatus);

        return movablePropertiesQueryable;
    }
}
