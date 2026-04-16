using ArtsakhApp.Application.ActionHistories;
using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.FileMetadataEntries;
using ArtsakhApp.Application.FileMetadataEntries.Models.Responses;
using ArtsakhApp.Application.News.Models.Commands;
using ArtsakhApp.Application.News.Models.Queries;
using ArtsakhApp.Application.News.Models.Responses;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.News;

public partial class NewsService(
    IApplicationDbContext context,
    IFileMetadataService fileMetadataService,
    IFileMetadataUrlHelper fileMetadataUrlHelper,
    IActionHistoryService actionHistoryService) : INewsService
{
    public async Task<Guid> CreateAsync(CreateNewsCommand command, CancellationToken cancellationToken)
    {
        var publishDate = DateTime.TryParse(command.PublishDate, out var dt) ? dt : DateTime.UtcNow;

        var newsItem = new NewsItem();
        context.NewsItems.Add(newsItem);

        var version = new NewsVersion
        {
            NewsItem = newsItem,
            PublishDate = publishDate,
            State = NewsState.Draft,
            Status = command.Status
        };

        if (command.MainImageId.HasValue)
        {
            version.MainImageId = command.MainImageId.Value;
        }

        if (command.AdditionalImageIds != null && command.AdditionalImageIds.Any())
        {
            version.AdditionalImages = command.AdditionalImageIds
                .Select(id => new NewsAdditionalImage { FileMetadataId = id })
                .ToList();
        }

        if (command.PdfIds != null && command.PdfIds.Any())
        {
            version.Pdfs = command.PdfIds.Select(id => new NewsPdf { FileMetadataId = id }).ToList();
        }

        var fileIdsToConfirm = new List<Guid>();
        if (command.MainImageId.HasValue) fileIdsToConfirm.Add(command.MainImageId.Value);
        if (command.AdditionalImageIds != null) fileIdsToConfirm.AddRange(command.AdditionalImageIds);
        if (command.PdfIds != null) fileIdsToConfirm.AddRange(command.PdfIds);

        if (fileIdsToConfirm.Any())
        {
            await fileMetadataService.ConfirmFileMetadataEntriesAsync(fileIdsToConfirm, cancellationToken);
        }

        if (command.Translations != null && command.Translations.Any())
        {
            version.Translations = command.Translations
                .Select(t => new NewsTranslation
                {
                    Language = t.Language,
                    Title = t.Title,
                    Description = t.Description
                }).ToList();
        }

        context.NewsVersions.Add(version);

        await context.SaveChangesAsync(cancellationToken);

        await actionHistoryService.CreateAsync(
            newsItem.Id,
            EntityType.News,
            HistoryEventType.Created,
            null,
            null,
            cancellationToken);

        return newsItem.Id;
    }

    public async Task UpdateAsync(UpdateNewsCommand command, CancellationToken cancellationToken)
    {
        var newsItem = await context.NewsItems
            .Include(n => n.Versions)
                .ThenInclude(v => v.Translations)
            .Include(n => n.Versions)
                .ThenInclude(v => v.AdditionalImages)
            .Include(n => n.Versions)
                .ThenInclude(v => v.Pdfs)
            .FirstOrDefaultAsync(n => n.Id == command.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(NewsItem), command.Id);

        var draftVersion = newsItem.Versions
            .Where(v => v.State == NewsState.Draft)
            .OrderByDescending(v => v.Created)
            .FirstOrDefault();

        NewsVersion targetVersion;

        if (draftVersion != null)
        {
            targetVersion = draftVersion;
        }
        else
        {
            var latestVersion = newsItem.Versions
                .OrderByDescending(v => v.Created)
                .FirstOrDefault()
                ?? throw new InvalidOperationException("NewsItem has no versions.");

            targetVersion = CreateNewVersionFromAsync(latestVersion, cancellationToken);

            context.NewsVersions.Add(targetVersion);
        }

        await ApplyUpdateToVersionAsync(targetVersion, command, cancellationToken);

        await context.SaveChangesAsync(cancellationToken);

        await actionHistoryService.CreateAsync(
            newsItem.Id,
            EntityType.News,
            HistoryEventType.Updated,
            null,
            null,
            cancellationToken);
    }

    private NewsVersion CreateNewVersionFromAsync(NewsVersion source, CancellationToken cancellationToken)
    {
        var newVersion = new NewsVersion
        {
            NewsItemId = source.NewsItemId,
            PublishDate = source.PublishDate,
            State = NewsState.Draft,
            Status = source.Status,
            MainImageId = source.MainImageId,
            Translations = source.Translations.Select(t => new NewsTranslation
            {
                Language = t.Language,
                Title = t.Title,
                Description = t.Description
            }).ToList(),
            AdditionalImages = source.AdditionalImages.Select(ai => new NewsAdditionalImage
            {
                FileMetadataId = ai.FileMetadataId
            }).ToList(),
            Pdfs = source.Pdfs.Select(p => new NewsPdf
            {
                FileMetadataId = p.FileMetadataId
            }).ToList()
        };

        return newVersion;
    }

    private async Task ApplyUpdateToVersionAsync(NewsVersion version, UpdateNewsCommand command, CancellationToken cancellationToken)
    {
        version.PublishDate = command.PublishDate;
        version.Status = command.Status;

        if (command.MainImageId.HasValue && command.MainImageId != version.MainImageId)
        {
            if (version.MainImageId.HasValue && version.MainImageId != Guid.Empty)
            {
                await fileMetadataService.DeleteFileMetadataAsync(version.MainImageId.Value, cancellationToken);
            }
            version.MainImageId = command.MainImageId.Value;
            await fileMetadataService.ConfirmFileMetadataEntryAsync(version.MainImageId.Value, cancellationToken);
        }

        if (command.AdditionalImageIds != null)
        {
            var currentAdditionalIds = version.AdditionalImages.Select(x => x.FileMetadataId).ToList();
            var newAdditionalIds = command.AdditionalImageIds;

            var toRemoveAdditional = currentAdditionalIds.Except(newAdditionalIds).ToList();
            var toAddAdditional = newAdditionalIds.Except(currentAdditionalIds).ToList();

            foreach (var id in toRemoveAdditional)
            {
                var link = version.AdditionalImages.First(x => x.FileMetadataId == id);
                context.NewsAdditionalImages.Remove(link);
                await fileMetadataService.DeleteFileMetadataAsync(id, cancellationToken);
            }

            foreach (var id in toAddAdditional)
            {
                version.AdditionalImages.Add(new NewsAdditionalImage { FileMetadataId = id });
                await fileMetadataService.ConfirmFileMetadataEntryAsync(id, cancellationToken);
            }
        }

        if (command.PdfIds != null)
        {
            var currentPdfIds = version.Pdfs.Select(x => x.FileMetadataId).ToList();
            var newPdfIds = command.PdfIds;

            var toRemovePdfs = currentPdfIds.Except(newPdfIds).ToList();
            var toAddPdfs = newPdfIds.Except(currentPdfIds).ToList();

            foreach (var id in toRemovePdfs)
            {
                var link = version.Pdfs.First(x => x.FileMetadataId == id);
                context.NewsPdfs.Remove(link);
                await fileMetadataService.DeleteFileMetadataAsync(id, cancellationToken);
            }

            foreach (var id in toAddPdfs)
            {
                version.Pdfs.Add(new NewsPdf { FileMetadataId = id });
                await fileMetadataService.ConfirmFileMetadataEntryAsync(id, cancellationToken);
            }
        }

        if (command.Translations != null)
        {
            context.NewsTranslations.RemoveRange(version.Translations.ToList());

            version.Translations = command.Translations
                .Select(t => new NewsTranslation
                {
                    Language = t.Language,
                    Title = t.Title,
                    Description = t.Description
                })
                .ToList();
        }
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var newsItem = await context.NewsItems
            .Include(n => n.Versions)
                .ThenInclude(v => v.AdditionalImages)
            .Include(n => n.Versions)
                .ThenInclude(v => v.Pdfs)
            .FirstOrDefaultAsync(n => n.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(NewsItem), id);

        if (newsItem.CurrentPublishedVersionId.HasValue)
        {
            newsItem.CurrentPublishedVersionId = null;
            await context.SaveChangesAsync(cancellationToken);
        }

        var fileIds = new HashSet<Guid>();
        foreach (var version in newsItem.Versions)
        {
            if (version.MainImageId.HasValue)
                fileIds.Add(version.MainImageId.Value);

            foreach (var img in version.AdditionalImages)
                fileIds.Add(img.FileMetadataId);

            foreach (var pdf in version.Pdfs)
                fileIds.Add(pdf.FileMetadataId);
        }

        context.NewsItems.Remove(newsItem);

        foreach (var fileId in fileIds)
        {
            await fileMetadataService.DeleteFileMetadataAsync(fileId, cancellationToken);
        }

        await context.SaveChangesAsync(cancellationToken);

        await actionHistoryService.CreateAsync(
            id,
            EntityType.News,
            HistoryEventType.Deleted,
            null,
            null,
            cancellationToken);
    }


    public async Task<NewsDetailResponse?> GetByIdAsync(Guid newsId, CancellationToken cancellationToken)
    {
        var newsItem = await context.NewsItems
            .Include(n => n.Versions)
                .ThenInclude(v => v.Translations)
            .Include(n => n.Versions)
                .ThenInclude(v => v.MainImage)
            .Include(n => n.Versions)
                .ThenInclude(v => v.AdditionalImages)
                    .ThenInclude(ai => ai.FileMetadata)
            .Include(n => n.Versions)
                .ThenInclude(v => v.Pdfs)
                    .ThenInclude(p => p.FileMetadata)
            .FirstOrDefaultAsync(n => n.Id == newsId, cancellationToken);

        if (newsItem == null) return null;

        // Management/admin always sees the **latest version** (Draft or Published)
        var latestVersion = newsItem.Versions
            .OrderByDescending(v => v.Created)
            .FirstOrDefault();

        if (latestVersion == null) return null;

        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();

        return new NewsDetailResponse
        {
            Id = newsItem.Id,
            PublishDate = latestVersion.PublishDate,
            State = latestVersion.State,
            Status = latestVersion.Status,

            MainImage = latestVersion.MainImage != null
                ? new FileMetadataResponse
                {
                    Id = latestVersion.MainImage.Id,
                    Filename = latestVersion.MainImage.Filename,
                    Path = latestVersion.MainImage.Path,
                    Extenstion = latestVersion.MainImage.Extenstion,
                    FileSize = latestVersion.MainImage.FileSize,
                    CopyPath = $"{copyPath}/{latestVersion.MainImage.Path}"
                }
                : null,

            Translations = latestVersion.Translations
                .Select(t => new NewsTranslationResponse
                {
                    Language = t.Language,
                    Title = t.Title,
                    Description = t.Description
                })
                .ToList(),

            AdditionalImages = latestVersion.AdditionalImages
                .Where(ai => ai.FileMetadata != null)
                .Select(ai => new FileMetadataResponse
                {
                    Id = ai.FileMetadata.Id,
                    Filename = ai.FileMetadata.Filename,
                    Path = ai.FileMetadata.Path,
                    Extenstion = ai.FileMetadata.Extenstion,
                    FileSize = ai.FileMetadata.FileSize,
                    CopyPath = $"{copyPath}/{ai.FileMetadata.Path}"
                })
                .ToList(),

            Pdfs = latestVersion.Pdfs
                .Where(p => p.FileMetadata != null)
                .Select(p => new FileMetadataResponse
                {
                    Id = p.FileMetadata.Id,
                    Filename = p.FileMetadata.Filename,
                    Path = p.FileMetadata.Path,
                    Extenstion = p.FileMetadata.Extenstion,
                    FileSize = p.FileMetadata.FileSize,
                    CopyPath = $"{copyPath}/{p.FileMetadata.Path}"
                })
                .ToList()
        };
    }

    public async Task<PaginatedList<NewsResponse>> GetPaginatedAsync(GetPaginatedNewsQuery request, CancellationToken cancellationToken)
    {
        var query = context.NewsItems
            .Include(n => n.Versions)
                .ThenInclude(v => v.Translations)
            .AsQueryable();

        if (request.State.HasValue)
            query = query.Where(n => n.Versions.OrderByDescending(v => v.Created).FirstOrDefault()!.State == request.State);

        if (request.Status.HasValue)
            query = query.Where(n => n.Versions.OrderByDescending(v => v.Created).FirstOrDefault()!.Status == request.Status);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(n => n.Created)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        var responses = items.Select(n =>
        {
            var latestVersion = n.Versions.OrderByDescending(v => v.Created).FirstOrDefault()!;
            var translation = latestVersion.Translations.FirstOrDefault(t => t.Language == request.Language);

            return new NewsResponse
            {
                Id = n.Id,
                Title = translation?.Title ?? string.Empty,
                PublishDate = latestVersion.PublishDate,
                State = latestVersion.State,
                Status = latestVersion.Status
            };
        }).ToList();

        return new PaginatedList<NewsResponse>(responses, totalCount, request.PageNumber, request.PageSize);
    }

    public async Task<PaginatedList<NewsListByLanguageResponse>> GetPaginatedByLanguageAsync(
    GetPaginatedNewsByLanguageQuery request,
    CancellationToken cancellationToken)
    {
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();

        var query = context.NewsItems
            .Where(n => n.CurrentPublishedVersionId != null)
            .Include(n => n.CurrentPublishedVersion)
                .ThenInclude(v => v!.Translations)
            .Include(n => n.CurrentPublishedVersion)
                .ThenInclude(v => v!.MainImage)
            .AsQueryable();

        if (request.State.HasValue)
            query = query.Where(x => x.CurrentPublishedVersion!.State == request.State);

        if (request.Status.HasValue)
            query = query.Where(x => x.CurrentPublishedVersion!.Status == request.Status);

        query = query.Where(x => x.CurrentPublishedVersion!.Translations.Any(t => t.Language == request.Language));

        var items = await query
            .OrderByDescending(x => x.CurrentPublishedVersion!.PublishDate)
            .Select(x => new NewsListByLanguageResponse
            {
                Id = x.Id,
                PublishDate = x.CurrentPublishedVersion!.PublishDate,
                State = x.CurrentPublishedVersion.State,
                Status = x.CurrentPublishedVersion.Status,
                Title = x.CurrentPublishedVersion.Translations
                            .Where(t => t.Language == request.Language)
                            .Select(t => t.Title)
                            .FirstOrDefault()!,
                Description = x.CurrentPublishedVersion.Translations
                            .Where(t => t.Language == request.Language)
                            .Select(t => t.Description)
                            .FirstOrDefault()!,
                MainImage = x.CurrentPublishedVersion.MainImage == null
                    ? null
                    : new FileMetadataResponse
                    {
                        Id = x.CurrentPublishedVersion.MainImage.Id,
                        Filename = x.CurrentPublishedVersion.MainImage.Filename,
                        Path = x.CurrentPublishedVersion.MainImage.Path,
                        Extenstion = x.CurrentPublishedVersion.MainImage.Extenstion,
                        FileSize = x.CurrentPublishedVersion.MainImage.FileSize,
                        CopyPath = $"{copyPath}/{x.CurrentPublishedVersion.MainImage.Path}"
                    }
            })
            .ToListAsync(cancellationToken);

        var totalCount = await query.CountAsync(cancellationToken);

        return new PaginatedList<NewsListByLanguageResponse>(
            items,
            totalCount,
            request.PageNumber,
            request.PageSize
        );
    }

    public async Task<NewsPublicDetailResponse?> GetByIdAndLanguageAsync(
        Guid id,
        Language language,
        CancellationToken cancellationToken)
    {
        var newsItem = await context.NewsItems
            .Include(n => n.CurrentPublishedVersion)
                .ThenInclude(v => v!.Translations)
            .Include(n => n.CurrentPublishedVersion)
                .ThenInclude(v => v!.MainImage)
            .Include(n => n.CurrentPublishedVersion)
                .ThenInclude(v => v!.AdditionalImages)
                    .ThenInclude(x => x.FileMetadata)
            .Include(n => n.CurrentPublishedVersion)
                .ThenInclude(v => v!.Pdfs)
                    .ThenInclude(x => x.FileMetadata)
            .FirstOrDefaultAsync(n => n.Id == id, cancellationToken);

        if (newsItem?.CurrentPublishedVersion == null)
            return null;

        var version = newsItem.CurrentPublishedVersion;
        var translation = version.Translations.FirstOrDefault(t => t.Language == language);
        if (translation == null)
            return null;

        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();

        return new NewsPublicDetailResponse
        {
            Id = newsItem.Id,
            PublishDate = version.PublishDate,
            State = version.State,
            Status = version.Status,
            Title = translation.Title,
            Description = translation.Description,
            MainImage = version.MainImage == null
                ? null
                : new FileMetadataResponse
                {
                    Id = version.MainImage.Id,
                    Filename = version.MainImage.Filename,
                    Path = version.MainImage.Path,
                    Extenstion = version.MainImage.Extenstion,
                    FileSize = version.MainImage.FileSize,
                    CopyPath = $"{copyPath}/{version.MainImage.Path}"
                },
            AdditionalImages = version.AdditionalImages
                .Where(x => x.FileMetadata != null)
                .Select(x => new FileMetadataResponse
                {
                    Id = x.FileMetadata.Id,
                    Filename = x.FileMetadata.Filename,
                    Path = x.FileMetadata.Path,
                    Extenstion = x.FileMetadata.Extenstion,
                    FileSize = x.FileMetadata.FileSize,
                    CopyPath = $"{copyPath}/{x.FileMetadata.Path}"
                })
                .ToList(),
            Pdfs = version.Pdfs
                .Where(x => x.FileMetadata != null)
                .Select(x => new FileMetadataResponse
                {
                    Id = x.FileMetadata.Id,
                    Filename = x.FileMetadata.Filename,
                    Path = x.FileMetadata.Path,
                    Extenstion = x.FileMetadata.Extenstion,
                    FileSize = x.FileMetadata.FileSize,
                    CopyPath = $"{copyPath}/{x.FileMetadata.Path}"
                })
                .ToList()
        };
    }

    public async Task ChangeStateAsync(Guid id, NewsState state, CancellationToken cancellationToken)
    {
        var newsItem = await context.NewsItems
            .Include(n => n.Versions)
            .FirstOrDefaultAsync(n => n.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(NewsItem), id);

        var latestVersion = newsItem.Versions.OrderByDescending(v => v.Created).FirstOrDefault()
            ?? throw new NotFoundException(nameof(NewsVersion), id);

        latestVersion.State = state;

        if (state == NewsState.Published)
        {
            newsItem.CurrentPublishedVersionId = latestVersion.Id;
        }

        await context.SaveChangesAsync(cancellationToken);

        var eventType = state switch
        {
            NewsState.Confirmed => HistoryEventType.Confirmed,
            NewsState.Published => HistoryEventType.Published,
            _ => HistoryEventType.Updated
        };

        await actionHistoryService.CreateAsync(
            id,
            EntityType.News,
            eventType,
            $"State changed to {state}",
            null,
            cancellationToken);
    }
}
