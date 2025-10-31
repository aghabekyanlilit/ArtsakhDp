using ArtsakhApp.Application.Statistics.Models.Responses;

namespace ArtsakhApp.Application.Statistics;
public interface IStatisticsService
{
    Task<StatisticsResponse> GetStatisticsAsync(CancellationToken cancellationToken);
}
