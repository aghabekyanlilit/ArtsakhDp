using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.Statistics.Models.Responses;

namespace ArtsakhApp.Application.Statistics;
public class StatisticsService(IApplicationDbContext context) : IStatisticsService
{
    public async Task<StatisticsResponse> GetStatisticsAsync(CancellationToken cancellationToken)
    {
        var peopleCount = await context.People.CountAsync(cancellationToken);
        var buildingsCount = await context.Buildings.CountAsync(cancellationToken);
        var landsCount = await context.Lands.CountAsync(cancellationToken);
        var movablePropsCount = await context.MovableProperties.CountAsync(cancellationToken);
        var legalPeopleCount = await context.LegalPeople.CountAsync(cancellationToken);

        return new StatisticsResponse
        {
            PeopleCount = peopleCount,
            BuildingsCount = buildingsCount,
            LandsCount = landsCount,
            MovablePropertiesCount = movablePropsCount,
            LegalPeopleCount = legalPeopleCount
        };
    }
}
