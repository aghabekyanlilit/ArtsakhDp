using System.Linq;
using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ArtsakhApp.Infrastructure._Common.Workers;

public class FileCleanupBackgroundService(
    IServiceScopeFactory scopeFactory,
    ILogger<FileCleanupBackgroundService> logger) : BackgroundService
{
    private readonly TimeSpan _cleanupInterval = TimeSpan.FromHours(12);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("File Cleanup Background Service is starting.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await PerformCleanupAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "An error occurred while performing file cleanup.");
            }

            await Task.Delay(_cleanupInterval, stoppingToken);
        }

        logger.LogInformation("File Cleanup Background Service is stopping.");
    }

    private async Task PerformCleanupAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        var fileStorageService = scope.ServiceProvider.GetRequiredService<IFileStorageService>();

        var threshold = DateTimeOffset.UtcNow.AddHours(-24);

        var filesToCleanup = await context.FileMetadataEntries
            .Where(x =>
                (x.Status == FileStatus.Temporary && x.Created < threshold) ||
                (x.Status == FileStatus.Deleted && x.LastModified < threshold))
            .ToListAsync(ct);

        if (filesToCleanup.Count == 0)
            return;

        logger.LogInformation("Found {Count} files to clean up.", filesToCleanup.Count);
        var fileIds = filesToCleanup.Select(x => x.Id).ToList();

        var referencedIds = new HashSet<Guid>();

        referencedIds.UnionWith(await context.PersonFiles
            .Where(x => fileIds.Contains(x.FileMetadataId))
            .Select(x => x.FileMetadataId)
            .ToListAsync(ct));

        referencedIds.UnionWith(await context.BuildingFiles
            .Where(x => fileIds.Contains(x.FileMetadataId))
            .Select(x => x.FileMetadataId)
            .ToListAsync(ct));

        referencedIds.UnionWith(await context.LandFiles
            .Where(x => fileIds.Contains(x.FileMetadataId))
            .Select(x => x.FileMetadataId)
            .ToListAsync(ct));

        referencedIds.UnionWith(await context.MovablePropertyFiles
            .Where(x => fileIds.Contains(x.FileMetadataId))
            .Select(x => x.FileMetadataId)
            .ToListAsync(ct));

        referencedIds.UnionWith(await context.LegalPersonFiles
            .Where(x => fileIds.Contains(x.FileMetadataId))
            .Select(x => x.FileMetadataId)
            .ToListAsync(ct));

        referencedIds.UnionWith(await context.NewsAdditionalImages
            .Where(x => fileIds.Contains(x.FileMetadataId))
            .Select(x => x.FileMetadataId)
            .ToListAsync(ct));

        referencedIds.UnionWith(await context.NewsPdfs
            .Where(x => fileIds.Contains(x.FileMetadataId))
            .Select(x => x.FileMetadataId)
            .ToListAsync(ct));

        referencedIds.UnionWith(await context.NewsVersions
            .Where(x => x.MainImageId.HasValue && fileIds.Contains(x.MainImageId.Value))
            .Select(x => x.MainImageId!.Value)
            .ToListAsync(ct));

        referencedIds.UnionWith(await context.Users
            .Where(x => x.ProfilePhotoId.HasValue && fileIds.Contains(x.ProfilePhotoId.Value))
            .Select(x => x.ProfilePhotoId!.Value)
            .ToListAsync(ct));

        referencedIds.UnionWith(await context.Conversations
            .Where(x => x.GroupPhotoId.HasValue && fileIds.Contains(x.GroupPhotoId.Value))
            .Select(x => x.GroupPhotoId!.Value)
            .ToListAsync(ct));

        var filesToDelete = filesToCleanup
            .Where(f => !referencedIds.Contains(f.Id))
            .ToList();

        foreach (var file in filesToDelete)
        {
            try
            {
                await fileStorageService.DeleteFileAsync(file.Path);
                context.FileMetadataEntries.Remove(file);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to delete file storage: {Path}", file.Path);
                continue;
            }

        }

        await context.SaveChangesAsync(ct);
    }
}
