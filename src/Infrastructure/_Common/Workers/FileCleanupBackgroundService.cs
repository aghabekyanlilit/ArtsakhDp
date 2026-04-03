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

        foreach (var file in filesToCleanup)
        {
            try
            {
                await fileStorageService.DeleteFileAsync(file.Path);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to delete file storage: {Path}", file.Path);
                continue;
            }

            context.FileMetadataEntries.Remove(file);
        }

        await context.SaveChangesAsync(ct);
    }
}
