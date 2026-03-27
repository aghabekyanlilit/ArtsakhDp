using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.News.Models.Commands;
using ArtsakhApp.Application.News.Models.Queries;
using ArtsakhApp.Application.News.Models.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.News;

public interface INewsService
{
    Task<Guid> CreateAsync(CreateNewsCommand command, CancellationToken cancellationToken);
    Task UpdateAsync(UpdateNewsCommand command, CancellationToken cancellationToken);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken);
    Task<NewsDetailResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<PaginatedList<NewsResponse>> GetPaginatedAsync(GetPaginatedNewsQuery request, CancellationToken cancellationToken);
    Task<PaginatedList<NewsListByLanguageResponse>> GetPaginatedByLanguageAsync(
       GetPaginatedNewsByLanguageQuery request,
       CancellationToken cancellationToken);

    Task<NewsPublicDetailResponse?> GetByIdAndLanguageAsync(
        Guid id,
        Language language,
        CancellationToken cancellationToken);

    Task ChangeStateAsync(Guid id, NewsState state, CancellationToken cancellationToken);
}
