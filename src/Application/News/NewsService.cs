using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application._Common.Mappings;
using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.FileMetadataEntries;
using ArtsakhApp.Application.FileMetadataEntries.Models.Responses;
using ArtsakhApp.Application.News.Models.Commands;
using ArtsakhApp.Application.News.Models.Queries;
using ArtsakhApp.Application.News.Models.Responses;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;
using Azure.Core;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Azure;

namespace ArtsakhApp.Application.News;

public partial class NewsService(
    IApplicationDbContext context,
    IFileMetadataService fileMetadataService,
    IFileMetadataUrlHelper fileMetadataUrlHelper) : INewsService
{
    public async Task<Guid> CreateAsync(CreateNewsCommand command, CancellationToken cancellationToken)
    {
        var publishDate = DateTime.TryParse(command.PublishDate, out var dt) ? dt : DateTime.UtcNow;

        var news = new NewsItem
        {
            PublishDate =publishDate,
            State = command.State,
            Status = command.Status
        };

        if (command.MainImage != null)
        {
            var metaCmd = fileMetadataService.PrepareFileMetadataEntriesRequests(new List<IFormFile> { command.MainImage }).First();
            var mainImageId = await fileMetadataService.CreateFileMetadataEntryAsync(metaCmd, cancellationToken);
            news.MainImageId = mainImageId;
        }

        if (command.AdditionalImages != null && command.AdditionalImages.Any())
        {
            var metaCmd = fileMetadataService.PrepareFileMetadataEntriesRequests(command.AdditionalImages);
            var additionalImageIds = await fileMetadataService.CreateFileMetadataEntriesAsync(metaCmd, cancellationToken);
            news.AdditionalImages = additionalImageIds
                .Select(id => new NewsAdditionalImage { FileMetadataId = id })
                .ToList();
        }

        if (command.PDFs != null && command.PDFs.Any())
        {
            var metaCmd = fileMetadataService.PrepareFileMetadataEntriesRequests(command.PDFs);
            var pdfIds = await fileMetadataService.CreateFileMetadataEntriesAsync(metaCmd, cancellationToken);
            news.Pdfs = pdfIds.Select(id => new NewsPdf { FileMetadataId = id }).ToList();
        }

        if (command.Translations != null && command.Translations.Any())
        {
            news.Translations = command.Translations
                .Select(t => new NewsTranslation
                {
                    Language = t.Language,
                    Title = t.Title,
                    Description = t.Description
                }).ToList();
        }

        context.NewsItems.Add(news);
        await context.SaveChangesAsync(cancellationToken);

        return news.Id;
    }

    public async Task UpdateAsync(UpdateNewsCommand command, CancellationToken cancellationToken)
    {
        var publishDate = DateTime.TryParse(command.PublishDate, out var dt) ? dt : DateTime.UtcNow;

        var news = await context.NewsItems
            .Include(n => n.Translations)
            .Include(n => n.AdditionalImages)
            .Include(n => n.Pdfs)
            .FirstOrDefaultAsync(n => n.Id == command.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(NewsItem), command.Id);

        news.PublishDate = publishDate;
        news.State = command.State;
        news.Status = command.Status;

        if (command.MainImage != null)
        {
            if (news.MainImageId.HasValue)
            {
                await fileMetadataService.DeleteFileMetadataAsync(news.MainImageId.Value, cancellationToken);
            }

            var metaCmd = fileMetadataService.PrepareFileMetadataEntriesRequests(new List<IFormFile> { command.MainImage }).First();
            var mainImageId = await fileMetadataService.CreateFileMetadataEntryAsync(metaCmd, cancellationToken);
            news.MainImageId = mainImageId;
        }

        if (command.AdditionalImages != null)
        {
            var existingPdfs = news.AdditionalImages.ToList();
            context.NewsAdditionalImages.RemoveRange(news.AdditionalImages);

            foreach (var img in existingPdfs)
            {
                await fileMetadataService.DeleteFileMetadataAsync(img.FileMetadataId, cancellationToken);
            }

            var metaCmd = fileMetadataService.PrepareFileMetadataEntriesRequests(command.AdditionalImages);
            var additionalImageIds = await fileMetadataService.CreateFileMetadataEntriesAsync(metaCmd, cancellationToken);
            news.AdditionalImages = additionalImageIds.Select(id => new NewsAdditionalImage { FileMetadataId = id }).ToList();
        }

        if (command.PDFs != null)
        {
            var existingPdfs = news.Pdfs.ToList();
            context.NewsPdfs.RemoveRange(news.Pdfs);

            foreach (var pdf in existingPdfs)
                await fileMetadataService.DeleteFileMetadataAsync(pdf.FileMetadataId, cancellationToken);

            var metaCmd = fileMetadataService.PrepareFileMetadataEntriesRequests(command.PDFs);
            var pdfIds = await fileMetadataService.CreateFileMetadataEntriesAsync(metaCmd, cancellationToken);
            news.Pdfs = pdfIds.Select(id => new NewsPdf { FileMetadataId = id }).ToList();
        }

        if (command.Translations != null)
        {
            news.Translations.Clear();
            news.Translations = command.Translations.Select(t => new NewsTranslation
            {
                Language = t.Language,
                Title = t.Title,
                Description = t.Description
            }).ToList();
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var news = await context.NewsItems
            .Include(n => n.Translations)
            .Include(n => n.AdditionalImages)
            .Include(n => n.Pdfs)
            .FirstOrDefaultAsync(n => n.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(NewsItem), id);

        if (news.MainImageId.HasValue)
            await fileMetadataService.DeleteFileMetadataAsync(news.MainImageId.Value, cancellationToken);

        foreach (var img in news.AdditionalImages)
            await fileMetadataService.DeleteFileMetadataAsync(img.FileMetadataId, cancellationToken);

        foreach (var pdf in news.Pdfs)
            await fileMetadataService.DeleteFileMetadataAsync(pdf.FileMetadataId, cancellationToken);

        context.NewsItems.Remove(news);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<NewsDetailResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var news = await context.NewsItems
            .Include(n => n.Translations)
            .Include(n => n.MainImage)
            .Include(n => n.AdditionalImages)
                .ThenInclude(ai => ai.FileMetadata)
            .Include(n => n.Pdfs)
                .ThenInclude(p => p.FileMetadata)
            .FirstOrDefaultAsync(n => n.Id == id, cancellationToken);

        if (news == null) return null;

        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();

        return new NewsDetailResponse
        {
            Id = news.Id,
            PublishDate = news.PublishDate,
            State = news.State,
            Status = news.Status,

            MainImage = news.MainImage != null
                ? new FileMetadataResponse
                {
                    Id = news.MainImage.Id,
                    Filename = news.MainImage.Filename,
                    Path = news.MainImage.Path,
                    Extenstion = news.MainImage.Extenstion,
                    FileSize = news.MainImage.FileSize,
                    CopyPath = $"{copyPath}/{news.MainImage.Path}"
                }
                : null,

            Translations = news.Translations.Select(t => new NewsTranslationResponse
            {
                Language = t.Language,
                Title = t.Title,
                Description = t.Description,
            }).ToList(),

            AdditionalImages = news.AdditionalImages
                .Where(a => a.FileMetadata != null)
                .Select(a => new FileMetadataResponse
                {
                    Id = a.FileMetadata.Id,
                    Filename = a.FileMetadata.Filename,
                    Path = a.FileMetadata.Path,
                    Extenstion = a.FileMetadata.Extenstion,
                    FileSize = a.FileMetadata.FileSize,
                    CopyPath = $"{copyPath}/{a.FileMetadata.Path}"
                }).ToList(),

            Pdfs = news.Pdfs
                .Where(p => p.FileMetadata != null)
                .Select(p => new FileMetadataResponse
                {
                    Id = p.FileMetadata.Id,
                    Filename = p.FileMetadata.Filename,
                    Path = p.FileMetadata.Path,
                    Extenstion = p.FileMetadata.Extenstion,
                    FileSize = p.FileMetadata.FileSize,
                    CopyPath = $"{copyPath}/{p.FileMetadata.Path}"
                }).ToList()
        };
    }

    public async Task<PaginatedList<NewsResponse>> GetPaginatedAsync(GetPaginatedNewsQuery request, CancellationToken cancellationToken)
    {
        var newsQuery = context.NewsItems.AsQueryable();

        if (request.State.HasValue)
            newsQuery = newsQuery.Where(n => n.State == request.State);

        if (request.Status.HasValue)
            newsQuery = newsQuery.Where(n => n.Status == request.Status);

        var totalCount = await newsQuery.CountAsync(cancellationToken);

        return await newsQuery
            .OrderByDescending(n => n.PublishDate)
            .Select(n => new NewsResponse
            {
                Id = n.Id,
                Title = n.Translations
                    .Where(t => t.Language == request.Language)
                    .Select(t => t.Title)
                    .FirstOrDefault(), 
                PublishDate = n.PublishDate,
                State = n.State,
                Status = n.Status
            })
            .PaginatedListAsync(request.PageNumber, request.PageSize, cancellationToken);
    }

    public async Task<PaginatedList<NewsListByLanguageResponse>> GetPaginatedByLanguageAsync(
        GetPaginatedNewsByLanguageQuery request,
        CancellationToken cancellationToken)
    {
        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();

        var query = context.NewsItems
            .AsNoTracking()
            .Include(x => x.MainImage)
            .Include(x => x.Translations)
            .AsQueryable();

        if (request.State.HasValue)
            query = query.Where(x => x.State == request.State);

        if (request.Status.HasValue)
            query = query.Where(x => x.Status == request.Status);

        query = query.Where(x => x.Translations.Any(t => t.Language == request.Language));

        return await query
            .OrderByDescending(x => x.PublishDate)
            .Select(x => new NewsListByLanguageResponse
            {
                Id = x.Id,
                PublishDate = x.PublishDate,
                State = x.State,
                Status = x.Status,
                Title = x.Translations
                    .Where(t => t.Language == request.Language)
                    .Select(t => t.Title)
                    .FirstOrDefault()!,
                Description = x.Translations
                    .Where(t => t.Language == request.Language)
                    .Select(t => t.Description)
                    .FirstOrDefault()!,
                MainImage = x.MainImage == null
                    ? null
                    : new FileMetadataResponse
                    {
                        Id = x.MainImage.Id,
                        Filename = x.MainImage.Filename,
                        Path = x.MainImage.Path,
                        Extenstion = x.MainImage.Extenstion,
                        FileSize = x.MainImage.FileSize,
                        CopyPath = $"{copyPath}/{x.MainImage.Path}"
                    }
            })
            .PaginatedListAsync(request.PageNumber, request.PageSize, cancellationToken);
    }

    public async Task<NewsPublicDetailResponse?> GetByIdAndLanguageAsync(
        Guid id,
        Language language,
        CancellationToken cancellationToken)
    {
        var news = await context.NewsItems
            .AsNoTracking()
            .Include(n => n.Translations)
            .Include(n => n.MainImage)
            .Include(n => n.AdditionalImages)
                .ThenInclude(x => x.FileMetadata)
            .Include(n => n.Pdfs)
                .ThenInclude(x => x.FileMetadata)
            .FirstOrDefaultAsync(n => n.Id == id, cancellationToken);

        if (news == null)
            return null;

        var translation = news.Translations.FirstOrDefault(t => t.Language == language);
        if (translation == null)
            return null;

        var copyPath = fileMetadataUrlHelper.GetFileMetadataCopyPath();

        return new NewsPublicDetailResponse
        {
            Id = news.Id,
            PublishDate = news.PublishDate,
            State = news.State,
            Status = news.Status,
            Title = translation.Title,
            Description = translation.Description,
            MainImage = news.MainImage == null
                ? null
                : new FileMetadataResponse
                {
                    Id = news.MainImage.Id,
                    Filename = news.MainImage.Filename,
                    Path = news.MainImage.Path,
                    Extenstion = news.MainImage.Extenstion,
                    FileSize = news.MainImage.FileSize,
                    CopyPath = $"{copyPath}/{news.MainImage.Path}"
                },
            AdditionalImages = news.AdditionalImages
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
            Pdfs = news.Pdfs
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
}
